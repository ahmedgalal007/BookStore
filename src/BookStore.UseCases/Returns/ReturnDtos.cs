namespace BookStore.UseCases.Returns;

/// <param name="Credit">What the customer gets back, in the invoice's currency. Zero until the books are received.</param>
public record ReturnDto(
  int Id,
  string Number,
  int OrderId,
  string OrderNumber,
  int InvoiceId,
  string CustomerName,
  string Status,
  string Reason,
  string? Notes,
  DateTime CreatedAtUtc,
  DateTime? ReceivedAtUtc,
  string Currency,
  decimal Credit,
  IReadOnlyList<ReturnLineDto> Lines);

/// <param name="BookId">The book.</param>
/// <param name="Title">Its title on the order.</param>
/// <param name="Quantity">Copies that the customer asked to return.</param>
/// <param name="RestockedQuantity">Copies that came back and can be sold again.</param>
/// <param name="DamagedQuantity">Copies that came back and can't be sold again.</param>
/// <param name="Credit">What the customer gets back for them.</param>
public record ReturnLineDto(int BookId, string Title, int Quantity, int RestockedQuantity, int DamagedQuantity,
  decimal Credit);
