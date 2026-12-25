using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.Infrastructure.Data.Queries;

/// <summary>What the tax authority should have a receipt for, but was never sent one.</summary>
internal static class DueReceipts
{
  /// <summary>Delivered sales to persons since the company issues receipts.</summary>
  public static async Task<IQueryable<InvoiceId>> FindSalesAsync(AppDbContext db, bool isProduction,
    CancellationToken ct, DateTime? deliveredAfterUtc = null)
  {
    var since = await db.TaxProfiles.Select(profile => profile.ReceiptsSinceUtc).SingleOrDefaultAsync(ct);
    if (since is null) return db.Invoices.Where(_ => false).Select(invoice => invoice.Id);

    // The order is delivered when its last shipment is, so one shipment after this moment is enough.
    var from = deliveredAfterUtc > since ? deliveredAfterUtc : since;
    return db.Invoices
      .Where(i => i.Status != InvoiceStatus.Void)
      .Where(i => db.Orders.Any(o => o.Id == i.OrderId && o.Status == OrderStatus.Delivered))
      .Where(i => db.Shipments.Any(s => s.OrderId == i.OrderId && s.DeliveredAtUtc >= from))
      .Where(i => db.Customers.Any(c => c.Id == i.CustomerId && (c.TaxDetails == null
        ? c.Type == CustomerType.Individual
        : c.TaxDetails.Type == TaxpayerType.Person)))
      .Where(i => !db.ElectronicReceipts.Any(
        r => r.InvoiceId == i.Id && r.ReturnId == null && r.IsProduction == isProduction))

      // The same as ElectronicDocument.CountsFor.
      .Where(i => !db.ElectronicInvoices.Any(d => d.InvoiceId == i.Id && (d.IsProduction || !isProduction)
        && (d.Status == ElectronicInvoiceStatus.Sending || d.Status == ElectronicInvoiceStatus.Submitted
          || d.Status == ElectronicInvoiceStatus.Valid || d.Status == ElectronicInvoiceStatus.CancellationRequested)))
      .Select(i => i.Id);
  }

  /// <summary>Received returns whose sale has an accepted receipt.</summary>
  public static IQueryable<CustomerReturnId> FindReturns(AppDbContext db, bool isProduction, DateTime receivedAfterUtc) =>
    db.CustomerReturns
      .Where(r => r.Status == ReturnStatus.Received && r.ReceivedAtUtc >= receivedAfterUtc)
      .Where(r => db.ElectronicReceipts.Any(d => d.InvoiceId == r.InvoiceId && d.ReturnId == null
        && d.IsProduction == isProduction && d.Status == ElectronicInvoiceStatus.Valid))
      .Where(r => !db.ElectronicReceipts.Any(d => d.ReturnId == r.Id && d.IsProduction == isProduction))
      .Select(r => r.Id);
}
