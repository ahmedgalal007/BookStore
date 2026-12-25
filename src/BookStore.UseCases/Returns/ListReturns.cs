using BookStore.Core.CustomerReturnAggregate;

namespace BookStore.UseCases.Returns;

public record ListReturnsQuery(ReturnStatus? Status, int Page, int PerPage) : IQuery<Result<PagedResult<ReturnDto>>>;

public class ListReturnsHandler(IReturnQueryService queries)
  : IQueryHandler<ListReturnsQuery, Result<PagedResult<ReturnDto>>>
{
  public async ValueTask<Result<PagedResult<ReturnDto>>> Handle(ListReturnsQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Status, query.Page, query.PerPage, ct);
}
