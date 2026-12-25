using System.Security.Cryptography;
using System.Text;
using Ardalis.Result;
using BookStore.Core;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure.Staff;

public class StaffSessions(AppDbContext db, UserManager<StaffUser> users, TimeProvider clock) : IStaffSessions
{
  // Checked when the email is unknown, so the answer takes as long as for a real account.
  private static readonly string _dummyHash = new PasswordHasher<StaffUser>().HashPassword(new StaffUser(), "dummy");

  public async Task<Result<SignedInDto>> SignInAsync(string email, Secret password, CancellationToken ct)
  {
    var user = await users.FindByEmailAsync(email.Trim());
    if (user is null)
    {
      users.PasswordHasher.VerifyHashedPassword(new StaffUser(), _dummyHash, password.Reveal());
      return WrongCredentials();
    }

    // The answer is the same for a wrong password, a locked and a turned-off account, so it gives nothing away.
    var isCorrect = await users.CheckPasswordAsync(user, password.Reveal());
    if (await users.IsLockedOutAsync(user) || !user.IsActive) return WrongCredentials();
    if (!isCorrect)
    {
      await users.AccessFailedAsync(user);
      return WrongCredentials();
    }

    await users.ResetAccessFailedCountAsync(user);

    var now = clock.GetUtcNow().UtcDateTime;
    await db.StaffSessions.Where(session => session.StaffUserId == user.Id && session.ExpiresAtUtc <= now)
      .ExecuteDeleteAsync(ct);

    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    db.StaffSessions.Add(new StaffSession
    {
      TokenHash = Hash(token),
      StaffUserId = user.Id,
      CreatedAtUtc = now,
      ExpiresAtUtc = now + StaffSession.IdleTime
    });
    await db.SaveChangesAsync(ct);

    return new SignedInDto(new Secret(token), ToCurrentStaff(user, [.. await users.GetRolesAsync(user)]));
  }

  public async Task<StaffSessionDto?> FindAsync(Secret token, CancellationToken ct)
  {
    var hash = Hash(token.Reveal());
    var now = clock.GetUtcNow().UtcDateTime;
    var found = await (
      from session in db.StaffSessions.AsNoTracking()
      join user in db.Users.AsNoTracking() on session.StaffUserId equals user.Id
      where session.TokenHash == hash && session.ExpiresAtUtc > now && user.IsActive
      select new
      {
        Session = session,
        User = user,
        Roles = (from userRole in db.UserRoles
                 join role in db.Roles on userRole.RoleId equals role.Id
                 where userRole.UserId == user.Id
                 select role.Name!).ToList()
      }).SingleOrDefaultAsync(ct);
    if (found is null) return null;

    await ExtendAsync(found.Session, now, ct);
    return new StaffSessionDto(found.Session.Id, ToCurrentStaff(found.User, found.Roles));
  }

  public Task EndAsync(int sessionId, CancellationToken ct) =>
    db.StaffSessions.Where(session => session.Id == sessionId).ExecuteDeleteAsync(ct);

  private async Task ExtendAsync(StaffSession session, DateTime now, CancellationToken ct)
  {
    var end = session.CreatedAtUtc + StaffSession.MaxAge;
    var expiresAt = now + StaffSession.IdleTime;
    if (expiresAt > end) expiresAt = end;

    // At most one write an hour, not one for every request.
    if (expiresAt - session.ExpiresAtUtc < TimeSpan.FromHours(1)) return;

    await db.StaffSessions.Where(s => s.Id == session.Id)
      .ExecuteUpdateAsync(update => update.SetProperty(s => s.ExpiresAtUtc, expiresAt), ct);
  }

  private static CurrentStaffDto ToCurrentStaff(StaffUser user, List<string> roles) =>
    new(user.Id, user.Name, user.Email!, user.MustChangePassword, roles,
      user.MustChangePassword ? [] : StaffRole.PermissionsOf(roles));

  private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

  private static Result WrongCredentials() =>
    BusinessRule.Broken("auth.wrong_credentials", "The email or password is wrong, or the account is locked or off.");
}
