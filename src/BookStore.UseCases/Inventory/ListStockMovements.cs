namespace BookStore.UseCases.Inventory;

public record ListStockMovementsQuery(StockMovementFilter Filter, int Page, int PerPage)
  : IQuery<Result<PagedResult<StockMovementDto>>>;

public class ListStockMovementsHandler(IInventoryQueryService queries)
  : IQueryHandler<ListStockMovementsQuery, Result<PagedResult<StockMovementDto>>>
{
  public async ValueTask<Result<PagedResult<StockMovementDto>>> Handle(ListStockMovementsQuery query,
    CancellationToken ct) =>
    await queries.ListMovementsAsync(query.Filter, query.Page, query.PerPage, ct);
}
