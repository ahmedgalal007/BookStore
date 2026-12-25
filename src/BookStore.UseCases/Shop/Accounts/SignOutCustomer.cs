namespace BookStore.UseCases.Shop.Accounts;

public record SignOutCustomerCommand(int SessionId) : ICommand<Result>;

public class SignOutCustomerHandler(ICustomerSessions sessions) : ICommandHandler<SignOutCustomerCommand, Result>
{
  public async ValueTask<Result> Handle(SignOutCustomerCommand command, CancellationToken ct)
  {
    await sessions.EndAsync(command.SessionId, ct);
    return Result.Success();
  }
}
