using Ardalis.Result;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.ElectronicInvoices;
using Mediator;
using Microsoft.Extensions.Hosting;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Keeps asking the tax authority about the invoices and credit notes that were sent. Those it is still checking are asked about
/// every time; valid ones once an hour for some days, because the buyer can still refuse them.
/// </summary>
internal class ElectronicInvoiceStatusChecker(IServiceScopeFactory scopes, IOptions<EtaOptions> options,
  TimeProvider clock, ILogger<ElectronicInvoiceStatusChecker> logger) : BackgroundService
{
  private const int BatchSize = 50;
  private static readonly TimeSpan _refusalPeriod = TimeSpan.FromDays(10);

  // The tax authority allows two questions a second, and one search every two seconds.
  private static readonly TimeSpan _pause = TimeSpan.FromSeconds(2);

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (!options.Value.IsConfigured) return;

    using var timer = new PeriodicTimer(options.Value.StatusCheckInterval, clock);
    while (await timer.WaitForNextTickAsync(stoppingToken))
    {
      try
      {
        await CheckAsync(stoppingToken);
      }
      catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
      {
        logger.LogError(ex, "Checking the e-invoices failed. It is tried again at the next turn.");
      }
    }
  }

  private async Task CheckAsync(CancellationToken ct)
  {
    using var listScope = scopes.CreateScope();
    var db = listScope.ServiceProvider.GetRequiredService<AppDbContext>();
    var invoices = await FindDue<ElectronicInvoice, ElectronicInvoiceId>(db).Select(d => d.InvoiceId).ToListAsync(ct);
    var returns = await FindDue<ElectronicCreditNote, ElectronicCreditNoteId>(db).Select(d => d.ReturnId).ToListAsync(ct);
    var commands = invoices.Select(ICommand<Result> (id) => new RefreshElectronicInvoiceCommand(id))
      .Concat(returns.Select(ICommand<Result> (id) => new RefreshElectronicCreditNoteCommand(id)));

    foreach (var command in commands)
    {
      // Each has its own scope, so that one failure doesn't spoil the next.
      using var scope = scopes.CreateScope();
      try
      {
        await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, ct);
      }
      catch (DbUpdateConcurrencyException)
      {
        logger.LogInformation("The document of {Command} was changed while its status was checked", command);
      }

      await Task.Delay(_pause, clock, ct);
    }
  }

  private IQueryable<TDocument> FindDue<TDocument, TId>(AppDbContext db)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    var now = clock.GetUtcNow().UtcDateTime;
    var hourAgo = now.AddHours(-1);
    var periodStart = now - _refusalPeriod;
    var isProduction = options.Value.IsProduction;

    return db.Set<TDocument>()
      .Where(d => d.IsProduction == isProduction)
      .Where(d => d.Status == ElectronicInvoiceStatus.Sending || d.Status == ElectronicInvoiceStatus.Submitted
        || ((d.Status == ElectronicInvoiceStatus.Valid || d.Status == ElectronicInvoiceStatus.CancellationRequested)
          && d.SentAtUtc > periodStart && (d.CheckedAtUtc == null || d.CheckedAtUtc < hourAgo)))
      .OrderBy(d => d.CheckedAtUtc ?? d.SentAtUtc)
      .Take(BatchSize);
  }
}
