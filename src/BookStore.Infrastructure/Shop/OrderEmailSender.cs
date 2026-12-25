using BookStore.Core.Interfaces;
using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Shop;
using BookStore.UseCases.Shop.OrderEmails;
using Microsoft.Extensions.Hosting;

namespace BookStore.Infrastructure.Shop;

/// <summary>Sends the emails about orders, and tries again later when the mail server doesn't take them.</summary>
public class OrderEmailSender(IServiceScopeFactory scopes, ShopSettings settings, TimeProvider clock,
  ILogger<OrderEmailSender> logger) : BackgroundService
{
  private const int BatchSize = 50;

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    using var timer = new PeriodicTimer(settings.OrderEmailInterval, clock);
    while (await timer.WaitForNextTickAsync(stoppingToken))
    {
      try
      {
        await SendDueAsync(stoppingToken);
      }
      catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
      {
        logger.LogError(ex, "Sending the emails about orders failed. It is tried again at the next turn.");
      }
    }
  }

  public async Task SendDueAsync(CancellationToken ct)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    using var listScope = scopes.CreateScope();
    var due = await listScope.ServiceProvider.GetRequiredService<AppDbContext>().OrderEmails.AsNoTracking()
      .Where(e => e.NextAttemptAtUtc <= now)
      .OrderBy(e => e.Id)
      .Take(BatchSize)
      .ToListAsync(ct);

    foreach (var email in due)
    {
      // Each has its own scope, so that one failure doesn't spoil the next.
      using var scope = scopes.CreateScope();
      await SendAsync(email, scope.ServiceProvider, ct);
    }
  }

  private async Task SendAsync(OrderEmail email, IServiceProvider services, CancellationToken ct)
  {
    var emails = services.GetRequiredService<AppDbContext>().OrderEmails;

    // Planning the next attempt first claims the email, so that several servers don't send it at once, and a server
    // that stops halfway leaves it to be tried again.
    var attempts = email.Attempts + 1;
    DateTime? retryAt = attempts <= OrderEmail.RetryDelays.Count
      ? clock.GetUtcNow().UtcDateTime + OrderEmail.RetryDelays[attempts - 1]
      : null;
    var claimed = await emails
      .Where(e => e.Id == email.Id && e.Attempts == email.Attempts && e.NextAttemptAtUtc != null)
      .ExecuteUpdateAsync(set => set
        .SetProperty(e => e.Attempts, attempts)
        .SetProperty(e => e.NextAttemptAtUtc, retryAt), ct);
    if (claimed == 0) return;

    DateTime? sentAt = null;
    try
    {
      if (await WriteAsync(email, services, ct) is (var to, var content))
      {
        await services.GetRequiredService<IEmailSender>()
          .SendEmailAsync(to, settings.EmailFrom, content.Subject, content.Text, content.Html);
        sentAt = clock.GetUtcNow().UtcDateTime;
      }
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      if (retryAt is null)
        logger.LogError(ex, "Email {OrderEmailId} about order {OrderId} was given up", email.Id, email.OrderId.Value);
      else
        logger.LogWarning(ex, "Email {OrderEmailId} about order {OrderId} was not sent. It is tried again at {RetryAt}",
          email.Id, email.OrderId.Value, retryAt);
      return;
    }

    // Not cancelled with the rest: the email has left, and must not leave again.
    await emails.Where(e => e.Id == email.Id).ExecuteUpdateAsync(set => set
      .SetProperty(e => e.NextAttemptAtUtc, (DateTime?)null)
      .SetProperty(e => e.SentAtUtc, sentAt), CancellationToken.None);
  }

  /// <summary>Null when the customer has no email, or when the news is no longer true.</summary>
  private async Task<(string To, EmailContent Content)?> WriteAsync(OrderEmail email, IServiceProvider services,
    CancellationToken ct)
  {
    var db = services.GetRequiredService<AppDbContext>();
    var order = await services.GetRequiredService<IOrderQueryService>().GetAsync(email.OrderId, ct);
    if (order is null || order.Status == OrderStatus.Cancelled.Name) return null;

    var recipient = await db.Orders.Where(o => o.Id == email.OrderId)
      .Join(db.Customers, o => o.CustomerId, c => c.Id, (o, c) => new
      {
        c.Email,
        CanOpenOrder = db.CustomerAccounts.Any(a => a.CustomerId == c.Id)
      })
      .SingleAsync(ct);
    if (recipient.Email is null) return null;

    var link = recipient.CanOpenOrder ? $"{settings.StorefrontUrl.TrimEnd('/')}/orders/{order.Id}" : null;
    if (email.ShipmentId is not { } shipmentId)
    {
      var invoiceNumber = order.InvoiceId is { } invoiceId ? DocumentNumber.ForInvoice(invoiceId) : null;
      return (recipient.Email, OrderEmailText.Confirmed(order, invoiceNumber, link));
    }

    // Once the parcel has arrived, saying that it is on its way would only confuse.
    var shipment = order.Shipments.Single(s => s.Id == shipmentId.Value);
    return shipment.Status == ShipmentStatus.Shipped.Name
      ? (recipient.Email, OrderEmailText.Shipped(order, shipment, link))
      : null;
  }
}
