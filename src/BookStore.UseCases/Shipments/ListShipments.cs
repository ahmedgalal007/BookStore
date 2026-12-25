using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

public record ListShipmentsQuery(ShipmentStatus? Status, int Page, int PerPage)
  : IQuery<Result<PagedResult<ShipmentDto>>>;

public class ListShipmentsHandler(IShipmentQueryService queries)
  : IQueryHandler<ListShipmentsQuery, Result<PagedResult<ShipmentDto>>>
{
  public async ValueTask<Result<PagedResult<ShipmentDto>>> Handle(ListShipmentsQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Status, query.Page, query.PerPage, ct);
}
