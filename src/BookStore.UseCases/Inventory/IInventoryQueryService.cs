using BookStore.Core.BookAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Inventory;

public interface IInventoryQueryService
{
  Task<PagedResult<InventoryItemDto>> ListAsync(InventoryFilter filter, int page, int perPage, CancellationToken ct);
  Task<PagedResult<PublisherInventoryDto>> ListPublishersAsync(string? search, int page, int perPage,
    CancellationToken ct);
  Task<PagedResult<StockMovementDto>> ListMovementsAsync(StockMovementFilter filter, int page, int perPage,
    CancellationToken ct);

  /// <summary>The copies of confirmed orders that haven't left the warehouse.</summary>
  Task<int> GetReservedAsync(BookId bookId, CancellationToken ct);
}

/// <param name="Search">Part of the title, author or ISBN.</param>
/// <param name="PublisherId">Only this publisher's books.</param>
/// <param name="OnlyLow">Only books that are low.</param>
public record InventoryFilter(string? Search, PublisherId? PublisherId, bool OnlyLow);

public record StockMovementFilter(BookId? BookId, PublisherId? PublisherId, StockPlace? Place, StockReason? Reason);
