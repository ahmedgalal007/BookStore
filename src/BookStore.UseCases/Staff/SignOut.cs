namespace BookStore.UseCases.Staff;

public record SignOutCommand(int SessionId) : ICommand<Result>;

public class SignOutHandler(IStaffSessions sessions) : ICommandHandler<SignOutCommand, Result>
{
  public async ValueTask<Result> Handle(SignOutCommand command, CancellationToken ct)
  {
    await sessions.EndAsync(command.SessionId, ct);
    return Result.Success();
  }
}
