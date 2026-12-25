using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.Invoices;

public record ListInvoicesQuery(InvoiceStatus? Status, CustomerId? CustomerId, bool OnlyRefundDue,
  bool OnlyReceiptProblems, int Page, int PerPage)
  : IQuery<Result<PagedResult<InvoiceSummaryDto>>>;

public class ListInvoicesHandler(IInvoiceQueryService queries)
  : IQueryHandler<ListInvoicesQuery, Result<PagedResult<InvoiceSummaryDto>>>
{
  public async ValueTask<Result<PagedResult<InvoiceSummaryDto>>> Handle(ListInvoicesQuery query,
    CancellationToken ct) =>
    await queries.ListAsync(query.Status, query.CustomerId, query.OnlyRefundDue, query.OnlyReceiptProblems, query.Page,
      query.PerPage, ct);
}
