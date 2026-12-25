namespace BookStore.Infrastructure.Staff;

/// <summary>One sign-in. Only a hash of its token is stored, so a copy of the database can't be used to sign in.</summary>
public class StaffSession
{
  /// <summary>A session ends after this long without use.</summary>
  public static readonly TimeSpan IdleTime = TimeSpan.FromHours(12);

  /// <summary>A session ends after this long, even when it is used.</summary>
  public static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

  public int Id { get; set; }
  public string TokenHash { get; set; } = null!;
  public int StaffUserId { get; set; }
  public DateTime CreatedAtUtc { get; set; }
  public DateTime ExpiresAtUtc { get; set; }
}
