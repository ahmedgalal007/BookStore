using Ardalis.Result;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Data.Queries;
using BookStore.UseCases.ElectronicInvoices;
using Mediator;
using Microsoft.Extensions.Hosting;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Sends the receipts of delivered sales and of returns, because the tax authority wants them within a day, and asks
/// what became of them. A receipt that wasn't accepted waits for a person to correct the cause and send it again.
/// </summary>
internal class ElectronicReceiptSender(IServiceScopeFactory scopes, IReceiptAuthority authority,
  IOptions<EtaOptions> options, TimeProvider clock, ILogger<ElectronicReceiptSender> logger) : BackgroundService
{
  private const int BatchSize = 200;

  /// <summary>
  /// Older ones are left to people, so that a changed setting or a forgotten switch doesn't send months of sales.
  /// </summary>
  private static readonly TimeSpan _automaticPeriod = TimeSpan.FromDays(3);

  // See ElectronicInvoiceStatusChecker.
  private static readonly TimeSpan _pause = TimeSpan.FromSeconds(2);

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (authority.Connection == TaxAuthorityConnection.NotConfigured) return;

    using var timer = new PeriodicTimer(options.Value.StatusCheckInterval, clock);
    while (await timer.WaitForNextTickAsync(stoppingToken))
    {
      try
      {
        await SendDueAsync(_pause, stoppingToken);
      }
      catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
      {
        logger.LogError(ex, "Sending the e-receipts failed. It is tried again at the next turn.");
      }
    }
  }

  public async Task SendDueAsync(TimeSpan pause, CancellationToken ct)
  {
    foreach (var command in await FindWorkAsync(ct))
    {
      // Each has its own scope, so that one failure doesn't spoil the next.
      using var scope = scopes.CreateScope();
      try
      {
        var result = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, ct);
        var error = result.ValidationErrors.FirstOrDefault();
        if (error?.ErrorCode is "receipt.sign_in_failed" or "einvoice.unavailable") return;
        if (error is not null) logger.LogInformation("{Command} wasn't possible: {Error}", command, error.ErrorMessage);
      }
      catch (DbUpdateException ex)
      {
        logger.LogInformation(ex, "{Command} met another change of the same receipt", command);
      }

      await Task.Delay(pause, clock, ct);
    }
  }

  private async Task<IReadOnlyList<ICommand<Result>>> FindWorkAsync(CancellationToken ct)
  {
    using var scope = scopes.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var isProduction = authority.IsProduction;
    var from = clock.GetUtcNow().UtcDateTime - _automaticPeriod;

    var unanswered = await db.ElectronicReceipts
      .Where(r => r.IsProduction == isProduction
        && (r.Status == ElectronicInvoiceStatus.Sending || r.Status == ElectronicInvoiceStatus.Submitted))
      .OrderBy(r => r.CheckedAtUtc ?? r.SentAtUtc)
      .Select(r => r.Number).Take(BatchSize).ToListAsync(ct);
    var sales = await (await DueReceipts.FindSalesAsync(db, isProduction, ct, from))
      .OrderBy(id => id).Take(BatchSize).ToListAsync(ct);
    var returns = await DueReceipts.FindReturns(db, isProduction, from)
      .OrderBy(id => id).Take(BatchSize).ToListAsync(ct);

    return
    [
      .. unanswered.Select(number => new RefreshReceiptCommand(number)),
      .. sales.Select(id => new SendSaleReceiptCommand(id)),
      .. returns.Select(id => new SendReturnReceiptCommand(id))
    ];
  }
}
