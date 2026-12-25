using BookStore.Core.CustomerAggregate;

namespace BookStore.UseCases.Customers;

public record UpdateCustomerCommand(CustomerId CustomerId, string Name, CustomerType Type, string? Phone,
  string? Email, string? Address, decimal DiscountPercent) : ICommand<Result>;

public class UpdateCustomerHandler(IRepository<Customer> customers) : ICommandHandler<UpdateCustomerCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateCustomerCommand command, CancellationToken ct)
  {
    var customer = await customers.GetByIdAsync(command.CustomerId, ct);
    if (customer is null) return Result.NotFound();

    customer.Update(command.Name, command.Type, command.Phone, command.Email, command.Address,
      command.DiscountPercent);
    await customers.SaveChangesAsync(ct);
    return Result.Success();
  }
}
