namespace BookStore.UseCases.Inventory;

public record ListInventoryQuery(InventoryFilter Filter, int Page, int PerPage)
  : IQuery<Result<PagedResult<InventoryItemDto>>>;

public class ListInventoryHandler(IInventoryQueryService queries)
  : IQueryHandler<ListInventoryQuery, Result<PagedResult<InventoryItemDto>>>
{
  public async ValueTask<Result<PagedResult<InventoryItemDto>>> Handle(ListInventoryQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Filter, query.Page, query.PerPage, ct);
}
