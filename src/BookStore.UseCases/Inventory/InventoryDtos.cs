using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UseCases.Inventory;

/// <param name="Available">Copies in the warehouse that can still be sold.</param>
/// <param name="Reserved">Copies in the warehouse that confirmed orders wait for.</param>
/// <param name="AtPublisher">Copies that the publisher still has, or null if it never told.</param>
/// <param name="PublisherReportedAtUtc">When it told.</param>
/// <param name="OnOrder">Copies that the publisher was asked for and that haven't arrived. Drafts don't count.</param>
/// <param name="IsLow">The book is sold, and no more copies than its low stock level are available.</param>
public record InventoryItemDto(
  int BookId,
  string Title,
  string? Isbn,
  int PublisherId,
  string PublisherName,
  bool IsActive,
  int Available,
  int Reserved,
  int? AtPublisher,
  DateTime? PublisherReportedAtUtc,
  int? LowStockLevel,
  int OnOrder,
  bool IsLow)
{
  /// <summary>Copies worth ordering from the publisher now. Zero when the book isn't low, or enough are on order.</summary>
  public int SuggestedOrder => IsLow ? PurchaseOrder.SuggestQuantity(LowStockLevel, Available, OnOrder) : 0;

  /// <summary>What a count of the shelf should find.</summary>
  public int OnHand => Available + Reserved;
}

/// <param name="Titles">Its books, those that are no longer sold too.</param>
/// <param name="LowTitles">Those of them that are low.</param>
public record PublisherInventoryDto(
  int PublisherId,
  string PublisherName,
  int Titles,
  int LowTitles,
  int Available,
  int Reserved,
  int AtPublisher)
{
  public int OnHand => Available + Reserved;
}

/// <param name="Place">Warehouse or Publisher.</param>
/// <param name="Balance">The copies there after the change. For the warehouse, those that can still be sold.</param>
public record StockMovementDto(
  long Id,
  DateTime OccurredAtUtc,
  int BookId,
  string Title,
  string PublisherName,
  string Place,
  string Reason,
  int Change,
  int Balance,
  int? OrderId,
  string? OrderNumber,
  int? PurchaseOrderId,
  string? PurchaseOrderNumber,
  string? Note);
