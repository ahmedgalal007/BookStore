using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.Invoices;

public interface IInvoiceQueryService
{
  Task<PagedResult<InvoiceSummaryDto>> ListAsync(InvoiceStatus? status, CustomerId? customerId, bool onlyRefundDue,
    bool onlyReceiptProblems, int page, int perPage, CancellationToken ct);
  Task<InvoiceDto?> GetAsync(InvoiceId invoiceId, CancellationToken ct);
}
