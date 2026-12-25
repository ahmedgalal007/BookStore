namespace BookStore.UseCases.Publishers;

public record ListPublishersQuery(string? Search, int Page, int PerPage) : IQuery<Result<PagedResult<PublisherDto>>>;

public class ListPublishersHandler(IPublisherQueryService queries)
  : IQueryHandler<ListPublishersQuery, Result<PagedResult<PublisherDto>>>
{
  public async ValueTask<Result<PagedResult<PublisherDto>>> Handle(ListPublishersQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Search, query.Page, query.PerPage, ct);
}
