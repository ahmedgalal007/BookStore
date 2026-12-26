namespace BookStore.UseCases.PurchaseOrders;

/// <param name="IsLate">Copies are still to arrive, and the day on which they were expected is over.</param>
/// <param name="Titles">How many different books it has.</param>
/// <param name="Copies">The ordered copies of all of them.</param>
/// <param name="ReceivedCopies">Those that arrived.</param>
public record PurchaseOrderSummaryDto(
  int Id,
  string Number,
  int PublisherId,
  string PublisherName,
  string Status,
  DateTime CreatedAtUtc,
  DateTime? SentAtUtc,
  DateOnly? ExpectedOn,
  bool IsLate,
  int Titles,
  int Copies,
  int ReceivedCopies);

/// <param name="CompanyName">Who orders, from the tax settings, or null if they have no name yet.</param>
public record PurchaseOrderDto(
  int Id,
  string Number,
  int PublisherId,
  string PublisherName,
  string Status,
  DateTime CreatedAtUtc,
  DateTime? SentAtUtc,
  DateOnly? ExpectedOn,
  bool IsLate,
  string? Notes,
  string? CompanyName,
  IReadOnlyList<PurchaseOrderLineDto> Lines);

public record PurchaseOrderLineDto(int BookId, string Title, string? Isbn, int Quantity, int ReceivedQuantity);
