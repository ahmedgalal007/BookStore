namespace BookStore.UseCases.Inventory;

public record ListPublisherInventoryQuery(string? Search, int Page, int PerPage)
  : IQuery<Result<PagedResult<PublisherInventoryDto>>>;

public class ListPublisherInventoryHandler(IInventoryQueryService queries)
  : IQueryHandler<ListPublisherInventoryQuery, Result<PagedResult<PublisherInventoryDto>>>
{
  public async ValueTask<Result<PagedResult<PublisherInventoryDto>>> Handle(ListPublisherInventoryQuery query,
    CancellationToken ct) =>
    await queries.ListPublishersAsync(query.Search, query.Page, query.PerPage, ct);
}
