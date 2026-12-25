using BookStore.Core.CustomerAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Invoices;

namespace BookStore.Infrastructure.Data.Queries;

public class InvoiceQueryService(AppDbContext db, ITaxAuthority taxAuthority,
  IReceiptAuthority receiptAuthority) : IInvoiceQueryService
{
  public async Task<UseCases.PagedResult<InvoiceSummaryDto>> ListAsync(InvoiceStatus? status, CustomerId? customerId,
    bool onlyRefundDue, bool onlyReceiptProblems, int page, int perPage, CancellationToken ct)
  {
    var invoices = db.Invoices.AsNoTracking();
    if (status is not null) invoices = invoices.Where(i => i.Status == status);
    if (customerId is { } id) invoices = invoices.Where(i => i.CustomerId == id);
    if (onlyRefundDue)
    {
      invoices = invoices.Where(i => i.Status != InvoiceStatus.Void && i.PaidAmount + i.CreditedAmount > i.Total);
    }

    var isProduction = taxAuthority.IsProduction;
    var areReceiptsProduction = receiptAuthority.IsProduction;
    var withoutReceipt = await DueReceipts.FindSalesAsync(db, areReceiptsProduction, ct);
    if (onlyReceiptProblems)
    {
      invoices = invoices.Where(i => withoutReceipt.Contains(i.Id)
        || db.ElectronicReceipts.Any(r => r.InvoiceId == i.Id && r.IsProduction == areReceiptsProduction
          && (r.Status == ElectronicInvoiceStatus.Failed || r.Status == ElectronicInvoiceStatus.Invalid)));
    }

    return await invoices
      .OrderByDescending(i => i.Id)
      .Select(i => new InvoiceSummaryDto(
        i.Id.Value,
        DocumentNumber.ForInvoice(i.Id.Value),
        i.OrderId.Value,
        DocumentNumber.ForOrder(i.OrderId.Value),
        i.CustomerId.Value,
        db.Customers.Where(c => c.Id == i.CustomerId).Select(c => c.Name).Single(),
        i.Status.Name,
        i.IssuedAtUtc,
        i.Currency.Name,
        i.Total,
        i.PaidAmount,
        i.Status == InvoiceStatus.Void || i.PaidAmount + i.CreditedAmount > i.Total
          ? 0 : i.Total - i.CreditedAmount - i.PaidAmount,
        i.Status == InvoiceStatus.Void || i.PaidAmount + i.CreditedAmount < i.Total
          ? 0 : i.PaidAmount + i.CreditedAmount - i.Total,
        db.ElectronicInvoices.Where(d => d.InvoiceId == i.Id && d.IsProduction == isProduction)
          .Select(d => d.Status.Name).SingleOrDefault()
          ?? db.ElectronicReceipts
            .Where(r => r.InvoiceId == i.Id && r.ReturnId == null && r.IsProduction == areReceiptsProduction)
            .Select(r => r.Status.Name).SingleOrDefault()
          ?? (withoutReceipt.Contains(i.Id) ? "Missing" : null)))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<InvoiceDto?> GetAsync(InvoiceId invoiceId, CancellationToken ct)
  {
    var invoice = await db.Invoices.AsNoTracking().SingleOrDefaultAsync(i => i.Id == invoiceId, ct);
    if (invoice is null) return null;

    var customer = await db.Customers.AsNoTracking().SingleAsync(c => c.Id == invoice.CustomerId, ct);

    var isProduction = taxAuthority.IsProduction;
    var electronicInvoice = await db.ElectronicInvoices.AsNoTracking()
      .SingleOrDefaultAsync(d => d.InvoiceId == invoiceId && d.IsProduction == isProduction, ct);

    var areReceiptsProduction = receiptAuthority.IsProduction;
    var receipt = await db.ElectronicReceipts.AsNoTracking().SingleOrDefaultAsync(
      r => r.InvoiceId == invoiceId && r.ReturnId == null && r.IsProduction == areReceiptsProduction, ct);
    var issuesReceipts = await db.TaxProfiles.AnyAsync(p => p.ReceiptsSinceUtc != null, ct);
    var isDelivered = await db.Orders.AnyAsync(
      o => o.Id == invoice.OrderId && o.Status == OrderStatus.Delivered, ct);

    return new InvoiceDto(
      invoice.Id.Value,
      DocumentNumber.ForInvoice(invoice.Id.Value),
      invoice.OrderId.Value,
      DocumentNumber.ForOrder(invoice.OrderId.Value),
      invoice.CustomerId.Value,
      customer.Name,
      invoice.Status.Name,
      invoice.IssuedAtUtc,
      invoice.Currency.Name,
      invoice.ExchangeRate,
      invoice.DiscountPercent,
      invoice.ShippingFee,
      invoice.Vat,
      invoice.Total,
      invoice.PaidAmount,
      invoice.CreditedAmount,
      invoice.Balance,
      invoice.RefundDue,
      invoice.Lines.Select(l => new InvoiceLineDto(l.BookId.Value, l.Title, l.UnitPrice, l.Quantity, l.Total,
        l.VatTreatment.Name, l.VatRate, l.Vat)).ToList(),
      invoice.Payments.OrderBy(p => p.PaidAtUtc)
        .Select(p => new PaymentDto(p.Amount, p.Method.Name, p.Reference, p.PaidAtUtc)).ToList(),
      electronicInvoice is null ? null : ElectronicDocumentDto.From(electronicInvoice),
      issuesReceipts && customer.TaxpayerType == TaxpayerType.Person,
      isDelivered,
      receipt is null ? null : ElectronicDocumentDto.From(receipt));
  }
}
