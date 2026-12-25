namespace BookStore.UseCases.Staff;

public interface IStaffAccounts
{
  Task<PagedResult<StaffMemberDto>> ListAsync(string? search, int page, int perPage, CancellationToken ct);

  /// <summary>The person must replace the temporary password when they first sign in.</summary>
  Task<Result<int>> CreateAsync(string name, string email, IReadOnlyCollection<string> roles, Secret temporaryPassword,
    CancellationToken ct);

  /// <summary>Turning an account off also signs the person out everywhere.</summary>
  Task<Result> UpdateAsync(int staffId, string name, string email, IReadOnlyCollection<string> roles, bool isActive,
    CancellationToken ct);

  /// <summary>Signs the person out everywhere and lifts a lockout.</summary>
  Task<Result> ResetPasswordAsync(int staffId, Secret temporaryPassword, CancellationToken ct);

  /// <summary>Signs the person out everywhere except in the given session.</summary>
  Task<Result> ChangePasswordAsync(int staffId, int sessionId, Secret currentPassword, Secret newPassword,
    CancellationToken ct);
}
