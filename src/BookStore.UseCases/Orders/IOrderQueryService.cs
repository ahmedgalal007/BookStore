using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Orders;

public interface IOrderQueryService
{
  Task<PagedResult<OrderSummaryDto>> ListAsync(OrderStatus? status, CustomerId? customerId, int page, int perPage,
    CancellationToken ct);
  Task<OrderDto?> GetAsync(OrderId orderId, CancellationToken ct);
}
