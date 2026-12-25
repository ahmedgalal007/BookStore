using BookStore.Core;

namespace BookStore.UseCases.Staff;

public record UpdateStaffMemberCommand(int StaffId, string Name, string Email, IReadOnlyCollection<string> Roles,
  bool IsActive, int ChangedByStaffId) : ICommand<Result>;

public class UpdateStaffMemberHandler(IStaffAccounts accounts) : ICommandHandler<UpdateStaffMemberCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateStaffMemberCommand command, CancellationToken ct)
  {
    // Nobody can shut themselves out, so there is always an administrator left.
    if (command.StaffId == command.ChangedByStaffId
      && !(command.IsActive && command.Roles.Contains(StaffRole.Administrator.Name)))
    {
      return BusinessRule.Broken("staff.own_access", "You can't turn off your own account or administrator role.");
    }

    return await accounts.UpdateAsync(command.StaffId, command.Name, command.Email, command.Roles, command.IsActive, ct);
  }
}
