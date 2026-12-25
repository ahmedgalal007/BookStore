using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.Invoices;

public record GetInvoiceQuery(InvoiceId InvoiceId) : IQuery<Result<InvoiceDto>>;

public class GetInvoiceHandler(IInvoiceQueryService queries) : IQueryHandler<GetInvoiceQuery, Result<InvoiceDto>>
{
  public async ValueTask<Result<InvoiceDto>> Handle(GetInvoiceQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.InvoiceId, ct) is { } invoice ? invoice : Result.NotFound();
}
