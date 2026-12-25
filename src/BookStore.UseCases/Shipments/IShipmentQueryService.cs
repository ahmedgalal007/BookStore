using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

public interface IShipmentQueryService
{
  Task<PagedResult<ShipmentDto>> ListAsync(ShipmentStatus? status, int page, int perPage, CancellationToken ct);
}
