using BookStore.UseCases.Staff;

namespace BookStore.UseCases.Shop.Accounts;

public record SignInCustomerCommand(string Email, Secret Password) : ICommand<Result<SignedInCustomerDto>>;

public class SignInCustomerHandler(ICustomerSessions sessions)
  : ICommandHandler<SignInCustomerCommand, Result<SignedInCustomerDto>>
{
  public async ValueTask<Result<SignedInCustomerDto>> Handle(SignInCustomerCommand command, CancellationToken ct) =>
    await sessions.SignInAsync(command.Email, command.Password, ct);
}
