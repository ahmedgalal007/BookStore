using Ardalis.Result;
using BookStore.Core;
using BookStore.Core.CustomerAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure.Shop;

public class CustomerAccounts(AppDbContext db, TimeProvider clock) : ICustomerAccounts
{
  private static readonly PasswordHasher<CustomerAccount> _hasher = new();

  private DateTime Now => clock.GetUtcNow().UtcDateTime;

  public async Task<Result> RegisterAsync(Customer customer, string email, Secret password, CancellationToken ct)
  {
    if (IsWeak(password)) return WeakPassword();
    if (await IsTakenAsync(email, ct)) return EmailTaken();

    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    db.Customers.Add(customer);
    await db.SaveChangesAsync(ct);

    var account = new CustomerAccount
    {
      CustomerId = customer.Id,
      Email = email.Trim(),
      NormalizedEmail = CustomerAccount.Normalize(email)
    };
    account.PasswordHash = Hash(account, password);
    db.CustomerAccounts.Add(account);
    try
    {
      await db.SaveChangesAsync(ct);
    }
    catch (DbUpdateException)
    {
      // Two requests at once can both pass the check above. The index lets only one of them in.
      await transaction.RollbackAsync(ct);
      if (await IsTakenAsync(email, ct)) return EmailTaken();
      throw;
    }

    await transaction.CommitAsync(ct);
    return Result.Success();
  }

  public Task<CustomerAccountDto?> GetAsync(int accountId, CancellationToken ct) => (
    from account in db.CustomerAccounts.AsNoTracking()
    join customer in db.Customers.AsNoTracking() on account.CustomerId equals customer.Id
    where account.Id == accountId
    select new CustomerAccountDto(account.Email, customer.Name, customer.Type.Name, customer.Phone, customer.Address,
      customer.DiscountPercent)).SingleOrDefaultAsync(ct);

  public async Task<Result> ChangePasswordAsync(int accountId, int sessionId, Secret currentPassword,
    Secret newPassword, CancellationToken ct)
  {
    var account = await db.CustomerAccounts.SingleOrDefaultAsync(a => a.Id == accountId, ct);
    if (account is null) return Result.NotFound();

    if (!IsCorrect(account, currentPassword))
    {
      return BusinessRule.Broken("account.wrong_password", "The current password is wrong.");
    }

    if (IsWeak(newPassword)) return WeakPassword();

    await SetPasswordAsync(account, newPassword, sessionId, ct);
    return Result.Success();
  }

  public async Task<Secret?> CreateResetTokenAsync(string email, CancellationToken ct)
  {
    var account = await db.CustomerAccounts
      .SingleOrDefaultAsync(a => a.NormalizedEmail == CustomerAccount.Normalize(email), ct);
    if (account is null || Now < account.ResetTokenCreatedAtUtc + CustomerAccount.TimeBetweenResets) return null;

    var token = SessionToken.Create();
    account.ResetTokenHash = SessionToken.Hash(token);
    account.ResetTokenCreatedAtUtc = Now;
    await db.SaveChangesAsync(ct);
    return new Secret(token);
  }

  public async Task<Result> ResetPasswordAsync(Secret token, Secret newPassword, CancellationToken ct)
  {
    var hash = SessionToken.Hash(token.Reveal());
    var oldest = Now - CustomerAccount.ResetTokenLifetime;
    var account = await db.CustomerAccounts
      .SingleOrDefaultAsync(a => a.ResetTokenHash == hash && a.ResetTokenCreatedAtUtc > oldest, ct);
    if (account is null) return BusinessRule.Broken("account.reset_expired", "The link was used or is too old.");

    if (IsWeak(newPassword)) return WeakPassword();

    account.FailedSignIns = 0;
    account.LockedUntilUtc = null;
    await SetPasswordAsync(account, newPassword, null, ct);
    return Result.Success();
  }

  internal static bool IsCorrect(CustomerAccount account, Secret password) =>
    _hasher.VerifyHashedPassword(account, account.PasswordHash, password.Reveal()) != PasswordVerificationResult.Failed;

  internal static string Hash(CustomerAccount account, Secret password) =>
    _hasher.HashPassword(account, password.Reveal());

  // A reset link that is still open must not work after the password changed.
  private async Task SetPasswordAsync(CustomerAccount account, Secret password, int? keptSessionId,
    CancellationToken ct)
  {
    account.PasswordHash = Hash(account, password);
    account.ResetTokenHash = null;
    account.ResetTokenCreatedAtUtc = null;

    await using var transaction = await db.Database.BeginTransactionAsync(ct);
    await db.SaveChangesAsync(ct);
    await db.CustomerSessions.Where(session => session.AccountId == account.Id && session.Id != keptSessionId)
      .ExecuteDeleteAsync(ct);
    await transaction.CommitAsync(ct);
  }

  private Task<bool> IsTakenAsync(string email, CancellationToken ct) =>
    db.CustomerAccounts.AnyAsync(a => a.NormalizedEmail == CustomerAccount.Normalize(email), ct);

  private static bool IsWeak(Secret password) => password.Reveal().Length < ICustomerAccounts.PasswordMinLength;

  private static Result WeakPassword() => BusinessRule.Broken("account.weak_password",
    $"The password needs at least {ICustomerAccounts.PasswordMinLength} characters.");

  private static Result EmailTaken() =>
    BusinessRule.Broken("account.email_taken", "There is already an account with this email.");
}
