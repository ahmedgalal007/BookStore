using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Orders;

public record ListOrdersQuery(OrderStatus? Status, CustomerId? CustomerId, int Page, int PerPage)
  : IQuery<Result<PagedResult<OrderSummaryDto>>>;

public class ListOrdersHandler(IOrderQueryService queries)
  : IQueryHandler<ListOrdersQuery, Result<PagedResult<OrderSummaryDto>>>
{
  public async ValueTask<Result<PagedResult<OrderSummaryDto>>> Handle(ListOrdersQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Status, query.CustomerId, query.Page, query.PerPage, ct);
}
