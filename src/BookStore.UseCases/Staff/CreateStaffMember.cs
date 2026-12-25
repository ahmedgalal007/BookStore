namespace BookStore.UseCases.Staff;

public record CreateStaffMemberCommand(string Name, string Email, IReadOnlyCollection<string> Roles,
  Secret TemporaryPassword) : ICommand<Result<int>>;

public class CreateStaffMemberHandler(IStaffAccounts accounts) : ICommandHandler<CreateStaffMemberCommand, Result<int>>
{
  public async ValueTask<Result<int>> Handle(CreateStaffMemberCommand command, CancellationToken ct) =>
    await accounts.CreateAsync(command.Name, command.Email, command.Roles, command.TemporaryPassword, ct);
}
