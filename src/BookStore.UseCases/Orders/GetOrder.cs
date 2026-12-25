using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Orders;

public record GetOrderQuery(OrderId OrderId) : IQuery<Result<OrderDto>>;

public class GetOrderHandler(IOrderQueryService queries) : IQueryHandler<GetOrderQuery, Result<OrderDto>>
{
  public async ValueTask<Result<OrderDto>> Handle(GetOrderQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.OrderId, ct) is { } order ? order : Result.NotFound();
}
