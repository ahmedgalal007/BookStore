using BookStore.Core.CustomerAggregate;

namespace BookStore.Infrastructure.Shop;

/// <summary>How a customer signs in to the storefront. ASP.NET Core Identity is only used for staff.</summary>
public class CustomerAccount
{
  public const int MaxFailedSignIns = 5;
  public static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);
  public static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromHours(1);

  /// <summary>Nobody can fill someone's mailbox by asking again and again.</summary>
  public static readonly TimeSpan TimeBetweenResets = TimeSpan.FromMinutes(2);

  public int Id { get; set; }
  public CustomerId CustomerId { get; set; }

  /// <summary>In upper case, so that each address has one account.</summary>
  public string NormalizedEmail { get; set; } = null!;
  public string Email { get; set; } = null!;
  public string PasswordHash { get; set; } = null!;
  public int FailedSignIns { get; set; }
  public DateTime? LockedUntilUtc { get; set; }
  public string? ResetTokenHash { get; set; }
  public DateTime? ResetTokenCreatedAtUtc { get; set; }

  public static string Normalize(string email) => email.Trim().ToUpperInvariant();
}

/// <summary>One sign-in of a customer. Only a hash of its token is stored.</summary>
public class CustomerSession
{
  /// <summary>A session ends after this long without use. Longer than for staff, because people shop now and then.</summary>
  public static readonly TimeSpan IdleTime = TimeSpan.FromDays(30);

  /// <summary>A session ends after this long, even when it is used.</summary>
  public static readonly TimeSpan MaxAge = TimeSpan.FromDays(180);

  public int Id { get; set; }
  public string TokenHash { get; set; } = null!;
  public int AccountId { get; set; }
  public DateTime CreatedAtUtc { get; set; }
  public DateTime ExpiresAtUtc { get; set; }
}
