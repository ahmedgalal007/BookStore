using BookStore.Core.CustomerAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.Customers;

public record SetCustomerTaxDetailsCommand(CustomerId CustomerId, TaxpayerType Type, string? TaxId, string? Country,
  PostalAddress Address) : ICommand<Result>;

public class SetCustomerTaxDetailsHandler(IRepository<Customer> customers)
  : ICommandHandler<SetCustomerTaxDetailsCommand, Result>
{
  public async ValueTask<Result> Handle(SetCustomerTaxDetailsCommand command, CancellationToken ct)
  {
    var customer = await customers.GetByIdAsync(command.CustomerId, ct);
    if (customer is null) return Result.NotFound();

    var details = CustomerTaxDetails.Create(command.Type, command.TaxId, command.Country, command.Address);
    if (!details.IsSuccess) return Result.Invalid(details.ValidationErrors);

    customer.SetTaxDetails(details.Value);
    await customers.SaveChangesAsync(ct);
    return Result.Success();
  }
}
