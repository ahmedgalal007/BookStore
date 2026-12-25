namespace BookStore.UseCases.Customers;

/// <param name="Search">Part of the name or phone number.</param>
/// <param name="Page">The page, from 1.</param>
/// <param name="PerPage">The page size.</param>
public record ListCustomersQuery(string? Search, int Page, int PerPage) : IQuery<Result<PagedResult<CustomerDto>>>;

public class ListCustomersHandler(ICustomerQueryService queries)
  : IQueryHandler<ListCustomersQuery, Result<PagedResult<CustomerDto>>>
{
  public async ValueTask<Result<PagedResult<CustomerDto>>> Handle(ListCustomersQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Search, query.Page, query.PerPage, ct);
}
