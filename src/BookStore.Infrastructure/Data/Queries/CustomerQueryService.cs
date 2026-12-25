using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Tax;

namespace BookStore.Infrastructure.Data.Queries;

public class CustomerQueryService(AppDbContext db) : ICustomerQueryService
{
  public Task<UseCases.PagedResult<CustomerDto>> ListAsync(string? search, int page, int perPage,
    CancellationToken ct)
  {
    var customers = db.Customers.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
      var text = search.Trim().ToLower();
      customers = customers.Where(c => c.Name.ToLower().Contains(text) || (c.Phone != null && c.Phone.Contains(text)));
    }

    return ToDto(customers.OrderBy(c => c.Name).ThenBy(c => c.Id)).ToPagedResultAsync(page, perPage, ct);
  }

  public Task<CustomerDto?> GetAsync(CustomerId customerId, CancellationToken ct) =>
    ToDto(db.Customers.AsNoTracking().Where(c => c.Id == customerId)).SingleOrDefaultAsync(ct);

  private static IQueryable<CustomerDto> ToDto(IQueryable<Customer> customers) =>
    customers.Select(c => new CustomerDto(c.Id.Value, c.Name, c.Type.Name, c.Phone, c.Email, c.Address,
      c.DiscountPercent, CustomerTaxDetailsDto.From(c.TaxDetails)));
}
