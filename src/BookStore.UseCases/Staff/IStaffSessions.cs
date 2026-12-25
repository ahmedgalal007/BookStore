namespace BookStore.UseCases.Staff;

/// <summary>Sessions are kept in the database, so signing out or turning an account off works at once.</summary>
public interface IStaffSessions
{
  Task<Result<SignedInDto>> SignInAsync(string email, Secret password, CancellationToken ct);

  /// <summary>The session of a token, or null when it ended or the account was turned off.</summary>
  Task<StaffSessionDto?> FindAsync(Secret token, CancellationToken ct);

  Task EndAsync(int sessionId, CancellationToken ct);
}
