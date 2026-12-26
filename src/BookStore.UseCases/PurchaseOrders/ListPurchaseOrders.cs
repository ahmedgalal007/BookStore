namespace BookStore.UseCases.PurchaseOrders;

public record ListPurchaseOrdersQuery(PurchaseOrderFilter Filter, int Page, int PerPage)
  : IQuery<Result<PagedResult<PurchaseOrderSummaryDto>>>;

public class ListPurchaseOrdersHandler(IPurchaseOrderQueryService queries)
  : IQueryHandler<ListPurchaseOrdersQuery, Result<PagedResult<PurchaseOrderSummaryDto>>>
{
  public async ValueTask<Result<PagedResult<PurchaseOrderSummaryDto>>> Handle(ListPurchaseOrdersQuery query,
    CancellationToken ct) =>
    await queries.ListAsync(query.Filter, query.Page, query.PerPage, ct);
}
