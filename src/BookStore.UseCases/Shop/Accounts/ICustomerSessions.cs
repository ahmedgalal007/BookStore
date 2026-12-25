using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Staff;

namespace BookStore.UseCases.Shop.Accounts;

/// <summary>The sessions of customers. They are apart from those of staff, so neither opens the other's endpoints.</summary>
public interface ICustomerSessions
{
  Task<Result<SignedInCustomerDto>> SignInAsync(string email, Secret password, CancellationToken ct);

  /// <summary>The session of a token, or null when it ended.</summary>
  Task<CustomerSessionDto?> FindAsync(Secret token, CancellationToken ct);

  Task EndAsync(int sessionId, CancellationToken ct);
}

public record CustomerSessionDto(int Id, int AccountId, CustomerId CustomerId);

public record SignedInCustomerDto(Secret Token, string Name);

/// <summary>The signed-in customer.</summary>
/// <param name="Email">What they sign in with.</param>
public record CustomerAccountDto(string Email, string Name, string Type, string? Phone, string? Address,
  decimal DiscountPercent);
