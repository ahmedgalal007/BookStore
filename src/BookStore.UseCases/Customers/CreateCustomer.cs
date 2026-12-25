using BookStore.Core.CustomerAggregate;

namespace BookStore.UseCases.Customers;

public record CreateCustomerCommand(string Name, CustomerType Type, string? Phone, string? Email, string? Address,
  decimal DiscountPercent) : ICommand<Result<CustomerId>>;

public class CreateCustomerHandler(IRepository<Customer> customers)
  : ICommandHandler<CreateCustomerCommand, Result<CustomerId>>
{
  public async ValueTask<Result<CustomerId>> Handle(CreateCustomerCommand command, CancellationToken ct)
  {
    var customer = new Customer(command.Name, command.Type);
    customer.Update(command.Name, command.Type, command.Phone, command.Email, command.Address,
      command.DiscountPercent);
    await customers.AddAsync(customer, ct);
    return customer.Id;
  }
}
