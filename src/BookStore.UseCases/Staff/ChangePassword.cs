namespace BookStore.UseCases.Staff;

public record ChangePasswordCommand(int StaffId, int SessionId, Secret CurrentPassword, Secret NewPassword) : ICommand<Result>;

public class ChangePasswordHandler(IStaffAccounts accounts) : ICommandHandler<ChangePasswordCommand, Result>
{
  public async ValueTask<Result> Handle(ChangePasswordCommand command, CancellationToken ct) =>
    await accounts.ChangePasswordAsync(command.StaffId, command.SessionId, command.CurrentPassword,
      command.NewPassword, ct);
}
