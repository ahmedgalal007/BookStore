using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UseCases.PurchaseOrders;

public interface IPurchaseOrderQueryService
{
  Task<PagedResult<PurchaseOrderSummaryDto>> ListAsync(PurchaseOrderFilter filter, int page, int perPage,
    CancellationToken ct);
  Task<PurchaseOrderDto?> GetAsync(PurchaseOrderId id, CancellationToken ct);
}

/// <param name="Status">Only orders with this status.</param>
/// <param name="PublisherId">Only orders to this publisher.</param>
/// <param name="OnlyOpen">Only drafts, and orders with copies that are still to arrive.</param>
public record PurchaseOrderFilter(PurchaseOrderStatus? Status, PublisherId? PublisherId, bool OnlyOpen);
