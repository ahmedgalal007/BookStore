using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Payouts;

public interface IPayoutQueryService
{
  /// <summary>What each publisher is owed, the largest due amounts first.</summary>
  Task<PagedResult<PublisherBalanceDto>> ListBalancesAsync(string? search, DateOnly today, int page, int perPage,
    CancellationToken ct);

  /// <summary>What one publisher is owed, due or not.</summary>
  Task<decimal> GetBalanceAsync(PublisherId publisherId, CancellationToken ct);

  Task<PublisherStatementDto?> GetStatementAsync(PublisherId publisherId, DateOnly from, DateOnly to, DateOnly today,
    CancellationToken ct);
}
