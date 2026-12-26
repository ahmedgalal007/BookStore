namespace BookStore.Storefront.Api;

// The JSON that the API's /Shop endpoints send and accept. Statuses and types are names, such as "Pending".

public record PagedList<T>(IReadOnlyList<T> Items, int Page, int TotalCount, int TotalPages);

public record CreatedItem(int Id);

/// <param name="Price">Null when it can't be converted to the chosen currency.</param>
public record Book(int Id, string Title, string? Author, string? Isbn, int PublisherId, string PublisherName,
  int? SeriesId, string? SeriesName, int? NumberInSeries, decimal? Price, string Currency, bool IsInStock,
  string? Description, Guid? CoverId, IReadOnlyList<Category> Categories);

public record Category(int Id, string Name);

public record Quote(string Currency, decimal DiscountPercent, IReadOnlyList<QuoteLine> Lines, decimal Subtotal,
  decimal ShippingFee, decimal Vat, decimal Total)
{
  public bool CanBeOrdered => Lines.All(line => line.Problem is null);
}

/// <param name="Problem">Why the line can't be ordered. It is translated like the code of an ApiException.</param>
public record QuoteLine(int BookId, string? Title, int Quantity, decimal? UnitPrice, decimal? Total, string? Problem,
  int? AvailableQuantity, Guid? CoverId);

public record NewOrder(Guid CheckoutId, string Currency, string Phone, string ShippingAddress, string? Notes,
  decimal ExpectedTotal, IReadOnlyList<CartItem> Items);

public record OrderSummary(int Id, string Number, string Status, DateTime CreatedAtUtc, string Currency, decimal Total);

public record Order(int Id, string Number, string Status, DateTime CreatedAtUtc, string Currency,
  decimal DiscountPercent, decimal Subtotal, decimal ShippingFee, decimal Vat, decimal Total,
  string ShippingAddress,
  string? InvoiceNumber, decimal? PaidAmount, decimal? CreditedAmount, decimal? RefundDue, decimal? Balance,
  string? ReceiptUrl,
  IReadOnlyList<OrderLine> Lines, IReadOnlyList<Shipment> Shipments);

public record OrderLine(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total);

public record Shipment(string Number, string Status, string? Carrier, string? TrackingNumber, DateTime? ShippedAtUtc,
  DateTime? DeliveredAtUtc, IReadOnlyList<ShipmentLine> Lines);

public record ShipmentLine(string Title, int Quantity);

public record SignedIn(string Token, string Name);

public record Account(string Email, string Name, string Type, string? Phone, string? Address, decimal DiscountPercent);
