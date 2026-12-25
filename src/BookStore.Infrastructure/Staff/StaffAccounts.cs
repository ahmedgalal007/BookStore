using Ardalis.Result;
using BookStore.Core;
using BookStore.Infrastructure.Activity;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Data.Queries;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure.Staff;

public class StaffAccounts(AppDbContext db, UserManager<StaffUser> users, ActivityRecorder activity) : IStaffAccounts
{
  public async Task<UseCases.PagedResult<StaffMemberDto>> ListAsync(string? search, int page, int perPage, CancellationToken ct)
  {
    var staff = db.Users.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
      var text = search.Trim().ToLower();
      staff = staff.Where(user => user.Name.ToLower().Contains(text) || user.Email!.ToLower().Contains(text));
    }

    return await staff.OrderBy(user => user.Name).ThenBy(user => user.Id)
      .Select(user => new StaffMemberDto(user.Id, user.Name, user.Email!,
        (from userRole in db.UserRoles
         join role in db.Roles on userRole.RoleId equals role.Id
         where userRole.UserId == user.Id
         orderby role.Id
         select role.Name!).ToList(),
        user.IsActive))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<Result<int>> CreateAsync(string name, string email, IReadOnlyCollection<string> roles,
    Secret temporaryPassword, CancellationToken ct)
  {
    var user = new StaffUser { Name = name.Trim(), MustChangePassword = true };
    SetEmail(user, email);

    // The activity log already has a transaction, unless this is the first administrator.
    await using var transaction = db.Database.CurrentTransaction is null
      ? await db.Database.BeginTransactionAsync(ct)
      : null;
    var result = await users.CreateAsync(user, temporaryPassword.Reveal());
    if (result.Succeeded) result = await users.AddToRolesAsync(user, roles.Distinct());
    if (!result.Succeeded) return ToError(result);

    if (transaction is not null) await transaction.CommitAsync(ct);
    return user.Id;
  }

  public async Task<Result> UpdateAsync(int staffId, string name, string email, IReadOnlyCollection<string> roles,
    bool isActive, CancellationToken ct)
  {
    if (await FindAsync(staffId) is not { } user) return Result.NotFound();

    user.Name = name.Trim();
    user.IsActive = isActive;
    SetEmail(user, email);
    var oldRoles = await users.GetRolesAsync(user);
    if (!oldRoles.ToHashSet().SetEquals(roles))
    {
      activity.Note(new ActivityDetail("Roles", string.Join(", ", oldRoles), string.Join(", ", roles.Distinct())));
    }

    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    var result = await users.UpdateAsync(user);
    if (result.Succeeded) result = await users.RemoveFromRolesAsync(user, oldRoles.Except(roles));
    if (result.Succeeded) result = await users.AddToRolesAsync(user, roles.Except(oldRoles));
    if (!result.Succeeded) return ToError(result);

    if (!isActive) await EndSessionsAsync(staffId, null, ct);
    await transaction.CommitAsync(ct);
    return Result.Success();
  }

  public async Task<Result> ResetPasswordAsync(int staffId, Secret temporaryPassword, CancellationToken ct)
  {
    if (await FindAsync(staffId) is not { } user) return Result.NotFound();

    user.MustChangePassword = true;
    user.LockoutEnd = null;
    user.AccessFailedCount = 0;

    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    var result = await users.RemovePasswordAsync(user);
    if (result.Succeeded) result = await users.AddPasswordAsync(user, temporaryPassword.Reveal());
    if (!result.Succeeded) return ToError(result);

    await EndSessionsAsync(staffId, null, ct);
    await transaction.CommitAsync(ct);
    return Result.Success();
  }

  public async Task<Result> ChangePasswordAsync(int staffId, int sessionId, Secret currentPassword, Secret newPassword,
    CancellationToken ct)
  {
    if (await FindAsync(staffId) is not { } user) return Result.NotFound();

    // Otherwise a person could keep the temporary password, which someone else knows.
    if (currentPassword.Reveal() == newPassword.Reveal())
    {
      return BusinessRule.Broken("staff.same_password", "The new password must be different from the current one.");
    }

    user.MustChangePassword = false;

    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    var result = await users.ChangePasswordAsync(user, currentPassword.Reveal(), newPassword.Reveal());
    if (!result.Succeeded) return ToError(result);

    await EndSessionsAsync(staffId, sessionId, ct);
    await transaction.CommitAsync(ct);
    return Result.Success();
  }

  private Task<StaffUser?> FindAsync(int staffId) =>
    db.Users.SingleOrDefaultAsync(user => user.Id == staffId);

  private Task EndSessionsAsync(int staffId, int? exceptSessionId, CancellationToken ct) =>
    db.StaffSessions.Where(session => session.StaffUserId == staffId && session.Id != exceptSessionId)
      .ExecuteDeleteAsync(ct);

  private static void SetEmail(StaffUser user, string email) => user.Email = user.UserName = email.Trim();

  private static Result ToError(IdentityResult result)
  {
    var error = result.Errors.First();
    return error.Code switch
    {
      nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) =>
        BusinessRule.Broken("staff.email_taken", error.Description),
      nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) =>
        BusinessRule.Broken("staff.invalid_email", error.Description),
      nameof(IdentityErrorDescriber.PasswordMismatch) =>
        BusinessRule.Broken("staff.wrong_password", error.Description),
      nameof(IdentityErrorDescriber.ConcurrencyFailure) =>
        BusinessRule.Broken("concurrency", error.Description),
      _ when error.Code.StartsWith("Password", StringComparison.Ordinal) =>
        BusinessRule.Broken("staff.weak_password", error.Description),
      _ => throw new InvalidOperationException($"Unexpected Identity error {error.Code}: {error.Description}")
    };
  }
}
