namespace BookStore.UseCases.Activity;

public record ListActivityQuery(ActivityFilter Filter, int Page, int PerPage) : IQuery<Result<PagedResult<ActivityDto>>>;

public class ListActivityHandler(IActivityQueryService queries)
  : IQueryHandler<ListActivityQuery, Result<PagedResult<ActivityDto>>>
{
  public async ValueTask<Result<PagedResult<ActivityDto>>> Handle(ListActivityQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Filter, query.Page, query.PerPage, ct);
}
