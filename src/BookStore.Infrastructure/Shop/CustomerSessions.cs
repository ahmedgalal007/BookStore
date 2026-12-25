using Ardalis.Result;
using BookStore.Core;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;

namespace BookStore.Infrastructure.Shop;

public class CustomerSessions(AppDbContext db, TimeProvider clock) : ICustomerSessions
{
  // Checked when the email is unknown, so the answer takes as long as for a real account.
  private static readonly CustomerAccount _dummy = CreateDummy();

  public async Task<Result<SignedInCustomerDto>> SignInAsync(string email, Secret password, CancellationToken ct)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    var account = await db.CustomerAccounts.AsNoTracking()
      .SingleOrDefaultAsync(a => a.NormalizedEmail == CustomerAccount.Normalize(email), ct);
    var isCorrect = CustomerAccounts.IsCorrect(account ?? _dummy, password);

    // The answer is the same for an unknown email, a wrong password and a locked account, so it gives nothing away.
    if (account is null || account.LockedUntilUtc > now) return WrongCredentials();
    if (!isCorrect)
    {
      await CountFailureAsync(account.Id, now, ct);
      return WrongCredentials();
    }

    if (account.FailedSignIns > 0)
    {
      await db.CustomerAccounts.Where(a => a.Id == account.Id)
        .ExecuteUpdateAsync(update => update.SetProperty(a => a.FailedSignIns, 0), ct);
    }

    await db.CustomerSessions.Where(session => session.AccountId == account.Id && session.ExpiresAtUtc <= now)
      .ExecuteDeleteAsync(ct);

    var token = SessionToken.Create();
    db.CustomerSessions.Add(new CustomerSession
    {
      TokenHash = SessionToken.Hash(token),
      AccountId = account.Id,
      CreatedAtUtc = now,
      ExpiresAtUtc = now + CustomerSession.IdleTime
    });
    await db.SaveChangesAsync(ct);

    var name = await db.Customers.Where(c => c.Id == account.CustomerId).Select(c => c.Name).SingleAsync(ct);
    return new SignedInCustomerDto(new Secret(token), name);
  }

  public async Task<CustomerSessionDto?> FindAsync(Secret token, CancellationToken ct)
  {
    var hash = SessionToken.Hash(token.Reveal());
    var now = clock.GetUtcNow().UtcDateTime;
    var found = await (
      from session in db.CustomerSessions.AsNoTracking()
      join account in db.CustomerAccounts.AsNoTracking() on session.AccountId equals account.Id
      where session.TokenHash == hash && session.ExpiresAtUtc > now
      select new { Session = session, account.CustomerId }).SingleOrDefaultAsync(ct);
    if (found is null) return null;

    await ExtendAsync(found.Session, now, ct);
    return new CustomerSessionDto(found.Session.Id, found.Session.AccountId, found.CustomerId);
  }

  public Task EndAsync(int sessionId, CancellationToken ct) =>
    db.CustomerSessions.Where(session => session.Id == sessionId).ExecuteDeleteAsync(ct);

  private async Task ExtendAsync(CustomerSession session, DateTime now, CancellationToken ct)
  {
    var end = session.CreatedAtUtc + CustomerSession.MaxAge;
    var expiresAt = now + CustomerSession.IdleTime;
    if (expiresAt > end) expiresAt = end;

    // At most one write a day, not one for every request.
    if (expiresAt - session.ExpiresAtUtc < TimeSpan.FromDays(1)) return;

    await db.CustomerSessions.Where(s => s.Id == session.Id)
      .ExecuteUpdateAsync(update => update.SetProperty(s => s.ExpiresAtUtc, expiresAt), ct);
  }

  // Counted in the database, so that guesses sent at the same time all count.
  private async Task CountFailureAsync(int accountId, DateTime now, CancellationToken ct)
  {
    await db.CustomerAccounts.Where(a => a.Id == accountId)
      .ExecuteUpdateAsync(update => update.SetProperty(a => a.FailedSignIns, a => a.FailedSignIns + 1), ct);
    await db.CustomerAccounts.Where(a => a.Id == accountId && a.FailedSignIns >= CustomerAccount.MaxFailedSignIns)
      .ExecuteUpdateAsync(update => update
        .SetProperty(a => a.FailedSignIns, 0)
        .SetProperty(a => a.LockedUntilUtc, now + CustomerAccount.LockoutTime), ct);
  }

  private static CustomerAccount CreateDummy()
  {
    var account = new CustomerAccount();
    account.PasswordHash = CustomerAccounts.Hash(account, new Secret("dummy"));
    return account;
  }

  private static Result WrongCredentials() =>
    BusinessRule.Broken("auth.wrong_credentials", "The email or password is wrong, or the account is locked.");
}
