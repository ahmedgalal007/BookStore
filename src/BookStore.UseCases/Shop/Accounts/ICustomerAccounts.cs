using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Staff;

namespace BookStore.UseCases.Shop.Accounts;

/// <summary>The accounts that customers make on the storefront. Each belongs to one customer record.</summary>
public interface ICustomerAccounts
{
  public const int PasswordMinLength = 8;

  /// <summary>Creates the customer and their account together.</summary>
  Task<Result> RegisterAsync(Customer customer, string email, Secret password, CancellationToken ct);

  Task<CustomerAccountDto?> GetAsync(int accountId, CancellationToken ct);

  /// <summary>Signs the customer out everywhere except in the given session.</summary>
  Task<Result> ChangePasswordAsync(int accountId, int sessionId, Secret currentPassword, Secret newPassword,
    CancellationToken ct);

  /// <summary>A token to choose a new password with, or null when there is no such account or one was just made.</summary>
  Task<Secret?> CreateResetTokenAsync(string email, CancellationToken ct);

  /// <summary>Works once. Signs the customer out everywhere and lifts a lockout.</summary>
  Task<Result> ResetPasswordAsync(Secret token, Secret newPassword, CancellationToken ct);
}
