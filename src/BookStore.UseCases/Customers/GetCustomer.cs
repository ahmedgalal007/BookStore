using BookStore.Core.CustomerAggregate;

namespace BookStore.UseCases.Customers;

public record GetCustomerQuery(CustomerId CustomerId) : IQuery<Result<CustomerDto>>;

public class GetCustomerHandler(ICustomerQueryService queries) : IQueryHandler<GetCustomerQuery, Result<CustomerDto>>
{
  public async ValueTask<Result<CustomerDto>> Handle(GetCustomerQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.CustomerId, ct) is { } customer ? customer : Result.NotFound();
}
