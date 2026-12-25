namespace BookStore.Admin.Api;

// The JSON that the API sends and accepts. Statuses, types and methods are names, such as "Pending".

public record PagedList<T>(IReadOnlyList<T> Items, int TotalCount);

public record CreatedItem(int Id);

public record Publisher(int Id, string Name);

public record BookSeries(int Id, string Name, int PublisherId, string PublisherName);

public record Book(int Id, string Title, string? Author, string? Isbn, int PublisherId, string PublisherName,
  int? SeriesId, string? SeriesName, int? NumberInSeries, decimal Price, string Currency, int StockQuantity,
  bool IsActive);

public record Customer(int Id, string Name, string Type, string? Phone, string? Email, string? Address,
  decimal DiscountPercent);

public record ExchangeRate(string Currency, int DecimalPlaces, decimal? RateToBase, DateTime? UpdatedAtUtc);

public record OrderSummary(int Id, string Number, int CustomerId, string CustomerName, string Status,
  DateTime CreatedAtUtc, string Currency, decimal Total);

public record Order(int Id, string Number, int CustomerId, string CustomerName, string? CustomerPhone, string Status,
  DateTime CreatedAtUtc, string Currency, decimal ExchangeRate, decimal DiscountPercent, decimal Subtotal,
  decimal ShippingFee, decimal Total, string ShippingAddress, string? Notes, int? InvoiceId, IReadOnlyList<OrderLine> Lines,
  IReadOnlyList<Shipment> Shipments, IReadOnlyList<CustomerReturn> Returns);

public record OrderLine(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total,
  int AllocatedQuantity, int ShippedQuantity, int DeliveredQuantity, int QuantityInReturns)
{
  public int QuantityToShip => Quantity - AllocatedQuantity;
  public int QuantityToReturn => DeliveredQuantity - QuantityInReturns;
}

public record Shipment(int Id, string Number, int OrderId, string OrderNumber, string CustomerName,
  string ShippingAddress, string Status, string? Carrier, string? TrackingNumber, DateTime CreatedAtUtc,
  DateTime? ShippedAtUtc, DateTime? DeliveredAtUtc, IReadOnlyList<ShipmentLine> Lines);

public record ShipmentLine(int BookId, string Title, int Quantity);

public record CustomerReturn(int Id, string Number, int OrderId, string OrderNumber, int InvoiceId, string CustomerName,
  string Status, string Reason, string? Notes, DateTime CreatedAtUtc, DateTime? ReceivedAtUtc, string Currency,
  decimal Credit, IReadOnlyList<ReturnLine> Lines);

public record ReturnLine(int BookId, string Title, int Quantity, int RestockedQuantity, int DamagedQuantity,
  decimal Credit);

public record InvoiceSummary(int Id, string Number, int OrderId, string OrderNumber, int CustomerId,
  string CustomerName, string Status, DateTime IssuedAtUtc, string Currency, decimal Total, decimal PaidAmount,
  decimal Balance, decimal RefundDue);

public record Invoice(int Id, string Number, int OrderId, string OrderNumber, int CustomerId, string CustomerName,
  string Status, DateTime IssuedAtUtc, string Currency, decimal ExchangeRate, decimal DiscountPercent,
  decimal ShippingFee, decimal Total, decimal PaidAmount, decimal CreditedAmount, decimal Balance,
  decimal RefundDue, IReadOnlyList<InvoiceLine> Lines, IReadOnlyList<Payment> Payments);

public record InvoiceLine(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total);

public record Payment(decimal Amount, string Method, string? Reference, DateTime PaidAtUtc);

public record SalesReport(string Currency, int InvoiceCount, int CopiesSold, decimal Invoiced, decimal Collected,
  decimal Outstanding, int CopiesReturned, decimal Returned, decimal RefundsDue, IReadOnlyList<SalesRow> ByPublisher,
  IReadOnlyList<SalesRow> TopBooks);

public record SalesRow(int Id, string Name, int Copies, decimal Amount);

public record PublisherBalance(int PublisherId, string PublisherName, string Currency, decimal Earned, decimal Paid,
  decimal Balance, decimal Due);

public record PayoutTerms(decimal SharePercent, string ShareBasis, int PaymentDays);

public record PublisherStatement(PublisherBalance Publisher, PayoutTerms Terms, decimal OpeningBalance, decimal Sold,
  decimal Returned, decimal Paid, decimal ClosingBalance, IReadOnlyList<StatementBook> Books,
  IReadOnlyList<Payout> Payouts);

public record StatementBook(int BookId, string Title, int CopiesSold, int CopiesReturned, decimal Amount);

public record Payout(int Id, decimal Amount, string Method, string? Reference, DateOnly PaidOn, bool IsCancelled);

public record PayoutInput(decimal Amount, string Method, string? Reference, DateOnly PaidOn);

public record BookQuantity(int BookId, int Quantity);

public record NewOrder(int CustomerId, string Currency, decimal ShippingFee, string? ShippingAddress,
  decimal? DiscountPercent, string? Notes, IReadOnlyList<BookQuantity> Items);

public record PaymentInput(decimal Amount, string Method, string? Reference);

public record NewReturn(IReadOnlyList<BookQuantity> Items, string Reason, string? Notes);

public record ReceivedCopies(int BookId, int Restocked, int Damaged);

public record ShipmentDispatch(string Carrier, string? TrackingNumber);

public record CurrentStaff(int Id, string Name, bool MustChangePassword, IReadOnlyList<string> Permissions);

public record SignedIn(string Token, CurrentStaff Staff);

public record StaffMember(int Id, string Name, string Email, IReadOnlyList<string> Roles, bool IsActive);

public class StaffInput
{
  public string Name { get; set; } = "";
  public string Email { get; set; } = "";
  public IReadOnlyCollection<string> Roles { get; set; } = [];
  public bool IsActive { get; set; } = true;
  public string TemporaryPassword { get; set; } = "";
}

public class BookInput
{
  public string Title { get; set; } = "";
  public string? Author { get; set; }
  public string? Isbn { get; set; }
  public int PublisherId { get; set; }
  public int? SeriesId { get; set; }
  public int? NumberInSeries { get; set; }
  public decimal Price { get; set; }
  public string Currency { get; set; } = Names.BaseCurrency;
  public int StockQuantity { get; set; }
  public bool IsActive { get; set; } = true;
}

public class CustomerInput
{
  public string Name { get; set; } = "";
  public string Type { get; set; } = Names.CustomerTypes[0];
  public string? Phone { get; set; }
  public string? Email { get; set; }
  public string? Address { get; set; }
  public decimal DiscountPercent { get; set; }
}

public static class Names
{
  public const string BaseCurrency = "EGP";
  public static readonly string[] CustomerTypes = ["Bookstore", "Library", "Individual"];
  public static readonly string[] PaymentMethods = ["Cash", "BankTransfer", "Card", "Cheque", "MobileWallet"];
  public static readonly string[] ShareBases = ["SalePrice", "CoverPrice"];
  public static readonly string[] StaffRoles =
    ["Administrator", "Manager", "CatalogEditor", "Sales", "Warehouse", "Accountant"];
  public static readonly string[] OrderStatuses =
    ["Pending", "Confirmed", "PartiallyShipped", "Shipped", "Delivered", "Cancelled"];
  public static readonly string[] ShipmentStatuses = ["Preparing", "Shipped", "Delivered", "Cancelled"];
  public static readonly string[] ReturnStatuses = ["Requested", "Received", "Cancelled"];
  public static readonly string[] ReturnReasons = ["Unsold", "Damaged", "WrongBook", "ChangedMind", "Other"];
  public static readonly string[] InvoiceStatuses = ["Unpaid", "PartiallyPaid", "Paid", "Void"];
}
