using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Invoices;

namespace BookStore.Infrastructure.Data.Queries;

public class InvoiceQueryService(AppDbContext db) : IInvoiceQueryService
{
  public Task<UseCases.PagedResult<InvoiceSummaryDto>> ListAsync(InvoiceStatus? status, CustomerId? customerId,
    bool onlyRefundDue, int page, int perPage, CancellationToken ct)
  {
    var invoices = db.Invoices.AsNoTracking();
    if (status is not null) invoices = invoices.Where(i => i.Status == status);
    if (customerId is { } id) invoices = invoices.Where(i => i.CustomerId == id);
    if (onlyRefundDue)
    {
      invoices = invoices.Where(i => i.Status != InvoiceStatus.Void && i.PaidAmount + i.CreditedAmount > i.Total);
    }

    return invoices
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
          ? 0 : i.PaidAmount + i.CreditedAmount - i.Total))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<InvoiceDto?> GetAsync(InvoiceId invoiceId, CancellationToken ct)
  {
    var invoice = await db.Invoices.AsNoTracking().SingleOrDefaultAsync(i => i.Id == invoiceId, ct);
    if (invoice is null) return null;

    var customerName = await db.Customers.Where(c => c.Id == invoice.CustomerId).Select(c => c.Name).SingleAsync(ct);

    return new InvoiceDto(
      invoice.Id.Value,
      DocumentNumber.ForInvoice(invoice.Id.Value),
      invoice.OrderId.Value,
      DocumentNumber.ForOrder(invoice.OrderId.Value),
      invoice.CustomerId.Value,
      customerName,
      invoice.Status.Name,
      invoice.IssuedAtUtc,
      invoice.Currency.Name,
      invoice.ExchangeRate,
      invoice.DiscountPercent,
      invoice.ShippingFee,
      invoice.Total,
      invoice.PaidAmount,
      invoice.CreditedAmount,
      invoice.Balance,
      invoice.RefundDue,
      invoice.Lines.Select(l => new InvoiceLineDto(l.BookId.Value, l.Title, l.UnitPrice, l.Quantity, l.Total)).ToList(),
      invoice.Payments.OrderBy(p => p.PaidAtUtc)
        .Select(p => new PaymentDto(p.Amount, p.Method.Name, p.Reference, p.PaidAtUtc)).ToList());
  }
}
