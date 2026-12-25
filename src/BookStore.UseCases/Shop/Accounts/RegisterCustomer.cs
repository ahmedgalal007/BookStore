using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Staff;

namespace BookStore.UseCases.Shop.Accounts;

/// <summary>
/// Makes an account with a new customer record and signs in. It never takes over a record that staff made with the
/// same email, because nobody checked that the email is theirs. Staff can give the new customer a discount.
/// </summary>
public record RegisterCustomerCommand(string Name, CustomerType Type, string Email, string? Phone, Secret Password)
  : ICommand<Result<SignedInCustomerDto>>;

public class RegisterCustomerHandler(ICustomerAccounts accounts, ICustomerSessions sessions)
  : ICommandHandler<RegisterCustomerCommand, Result<SignedInCustomerDto>>
{
  public async ValueTask<Result<SignedInCustomerDto>> Handle(RegisterCustomerCommand command, CancellationToken ct)
  {
    var customer = new Customer(command.Name, command.Type);
    customer.Update(command.Name, command.Type, command.Phone, command.Email, null, 0);

    var registered = await accounts.RegisterAsync(customer, command.Email, command.Password, ct);
    return registered.IsSuccess ? await sessions.SignInAsync(command.Email, command.Password, ct) : registered;
  }
}
