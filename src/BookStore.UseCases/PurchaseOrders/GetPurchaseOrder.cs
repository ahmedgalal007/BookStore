using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UseCases.PurchaseOrders;

public record GetPurchaseOrderQuery(PurchaseOrderId PurchaseOrderId) : IQuery<Result<PurchaseOrderDto>>;

public class GetPurchaseOrderHandler(IPurchaseOrderQueryService queries)
  : IQueryHandler<GetPurchaseOrderQuery, Result<PurchaseOrderDto>>
{
  public async ValueTask<Result<PurchaseOrderDto>> Handle(GetPurchaseOrderQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.PurchaseOrderId, ct) is { } purchaseOrder ? purchaseOrder : Result.NotFound();
}
