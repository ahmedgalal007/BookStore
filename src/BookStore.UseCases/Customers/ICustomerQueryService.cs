using BookStore.Core.CustomerAggregate;

namespace BookStore.UseCases.Customers;

public interface ICustomerQueryService
{
  Task<PagedResult<CustomerDto>> ListAsync(string? search, int page, int perPage, CancellationToken ct);
  Task<CustomerDto?> GetAsync(CustomerId customerId, CancellationToken ct);
}
