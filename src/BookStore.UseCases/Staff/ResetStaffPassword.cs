namespace BookStore.UseCases.Staff;

public record ResetStaffPasswordCommand(int StaffId, Secret TemporaryPassword) : ICommand<Result>;

public class ResetStaffPasswordHandler(IStaffAccounts accounts) : ICommandHandler<ResetStaffPasswordCommand, Result>
{
  public async ValueTask<Result> Handle(ResetStaffPasswordCommand command, CancellationToken ct) =>
    await accounts.ResetPasswordAsync(command.StaffId, command.TemporaryPassword, ct);
}
