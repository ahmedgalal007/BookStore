namespace BookStore.Admin.Api;

// The JSON that the API sends and accepts. Statuses, types and methods are names, such as "Pending".

public record PagedList<T>(IReadOnlyList<T> Items, int TotalCount);

public record CreatedItem(int Id);

public record Publisher(int Id, string Name);

public record BookSeries(int Id, string Name, int PublisherId, string PublisherName,
  IReadOnlyList<CategoryName> Categories);

/// <summary>BookCount includes the books that are in it through their series.</summary>
public record Category(int Id, string Name, int BookCount);

public record CategoryName(int Id, string Name);

public record Book(int Id, string Title, string? Author, string? Isbn, int PublisherId, string PublisherName,
  int? SeriesId, string? SeriesName, int? NumberInSeries, decimal Price, string Currency, int StockQuantity,
  int? PublisherStock,
  bool IsActive, bool IsVatable, string? ItemCode, string? Description, Guid? CoverId,
  IReadOnlyList<CategoryName> Categories, IReadOnlyList<CategoryName> SeriesCategories);

/// <summary>OnHand is all that a count of the shelf should find: what can be sold and what confirmed orders wait for.</summary>
public record InventoryItem(int BookId, string Title, string? Isbn, int PublisherId, string PublisherName, bool IsActive,
  int Available, int Reserved, int OnHand, int? AtPublisher, DateTime? PublisherReportedAtUtc, int? LowStockLevel,
  int OnOrder, bool IsLow, int SuggestedOrder);

public record PublisherInventory(int PublisherId, string PublisherName, int Titles, int LowTitles, int Available,
  int Reserved, int OnHand, int AtPublisher);

public record StockMovement(long Id, DateTime OccurredAtUtc, int BookId, string Title, string PublisherName,
  string Place, string Reason, int Change, int Balance, int? OrderId, string? OrderNumber,
  int? PurchaseOrderId, string? PurchaseOrderNumber, string? Note);

public record StockAdjustment(int Change, string Reason, string? Note);

public record StockCount(int Counted, int Expected, string? Note);

public record LowStockLevel(int? Level);

public record PublisherStockInput(IReadOnlyList<BookQuantity> Items, string? Note);

public record PurchaseOrderSummary(int Id, string Number, int PublisherId, string PublisherName, string Status,
  DateTime CreatedAtUtc, DateTime? SentAtUtc, DateOnly? ExpectedOn, bool IsLate, int Titles, int Copies,
  int ReceivedCopies);

public record PurchaseOrder(int Id, string Number, int PublisherId, string PublisherName, string Status,
  DateTime CreatedAtUtc, DateTime? SentAtUtc, DateOnly? ExpectedOn, bool IsLate, string? Notes, string? CompanyName,
  IReadOnlyList<PurchaseOrderLine> Lines);

public record PurchaseOrderLine(int BookId, string Title, string? Isbn, int Quantity, int ReceivedQuantity)
{
  public int QuantityToReceive => Quantity - ReceivedQuantity;
}

public record PurchaseOrderInput(IReadOnlyList<BookQuantity> Items, string? Notes);

public record PurchaseOrderDispatch(DateOnly? ExpectedOn);

public record Customer(int Id, string Name, string Type, string? Phone, string? Email, string? Address,
  decimal DiscountPercent, CustomerTaxDetails? TaxDetails);

public record CustomerTaxDetails(string Type, string? TaxId, string Country, string Governorate, string City,
  string Street, string BuildingNumber);

public record ExchangeRate(string Currency, int DecimalPlaces, decimal? RateToBase, DateTime? UpdatedAtUtc);

public record OrderSummary(int Id, string Number, int CustomerId, string CustomerName, string Status,
  DateTime CreatedAtUtc, string Currency, decimal Total);

public record Order(int Id, string Number, int CustomerId, string CustomerName, string? CustomerPhone, string Status,
  DateTime CreatedAtUtc, string Currency, decimal ExchangeRate, decimal DiscountPercent, decimal Subtotal,
  decimal ShippingFee, decimal Vat, decimal Total, string ShippingAddress, string? Notes, int? InvoiceId,
  IReadOnlyList<OrderLine> Lines,
  IReadOnlyList<Shipment> Shipments, IReadOnlyList<CustomerReturn> Returns);

public record OrderLine(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total, decimal Vat,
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
  decimal Credit, bool NeedsCreditNote, ElectronicDocument? CreditNote,
  bool NeedsReceipt, ElectronicDocument? Receipt, IReadOnlyList<ReturnLine> Lines);

public record ReturnLine(int BookId, string Title, int Quantity, int RestockedQuantity, int DamagedQuantity,
  decimal Credit);

public record InvoiceSummary(int Id, string Number, int OrderId, string OrderNumber, int CustomerId,
  string CustomerName, string Status, DateTime IssuedAtUtc, string Currency, decimal Total, decimal PaidAmount,
  decimal Balance, decimal RefundDue, string? ElectronicStatus);

public record Invoice(int Id, string Number, int OrderId, string OrderNumber, int CustomerId, string CustomerName,
  string Status, DateTime IssuedAtUtc, string Currency, decimal ExchangeRate, decimal DiscountPercent,
  decimal ShippingFee, decimal Vat, decimal Total, decimal PaidAmount, decimal CreditedAmount, decimal Balance,
  decimal RefundDue, IReadOnlyList<InvoiceLine> Lines, IReadOnlyList<Payment> Payments,
  ElectronicDocument? ElectronicInvoice, bool GetsReceipt, bool IsDelivered, ElectronicDocument? ElectronicReceipt);

public record ElectronicDocument(string Status, bool IsProduction, DateTime SentAtUtc, string? Uuid, string? Error,
  string? CancelReason, string? PublicUrl);

public record InvoiceLine(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total,
  string VatTreatment, decimal VatRate, decimal Vat);

public record Payment(decimal Amount, string Method, string? Reference, DateTime PaidAtUtc);

public record SalesReport(string Currency, int InvoiceCount, int CopiesSold, decimal Invoiced, decimal Collected,
  decimal Outstanding, int CopiesReturned, decimal Returned, decimal RefundsDue, IReadOnlyList<SalesRow> ByPublisher,
  IReadOnlyList<SalesRow> TopBooks);

public record SalesRow(int Id, string Name, int Copies, decimal Amount);

public record VatReport(string Currency, int InvoiceCount, decimal Sales, decimal Vat, IReadOnlyList<VatReportRow> Rows);

public record VatReportRow(string Treatment, decimal Rate, decimal Sales, decimal Vat);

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

/// <summary>One thing that a member of staff did. Its texts are "Activity_" and the action's name.</summary>
public record ActivityItem(long Id, DateTime OccurredAtUtc, int StaffId, string StaffName, string Action, string Subject,
  int? SubjectId, string SubjectText, IReadOnlyList<ActivityDetail> Details);

/// <summary>Both values are null when the API only says that the field changed.</summary>
public record ActivityDetail(string Field, string? From, string? To);

public record ActivityPerson(int Id, string Name);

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
  public bool IsVatable { get; set; }
  public string? ItemCode { get; set; }
  public string? Description { get; set; }
  public IReadOnlyCollection<int> CategoryIds { get; set; } = [];
}

public class SeriesInput
{
  public string Name { get; set; } = "";
  public IReadOnlyCollection<int> CategoryIds { get; set; } = [];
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

public class CustomerTaxInput
{
  public string Type { get; set; } = Names.TaxpayerTypes[0];
  public string? TaxId { get; set; }
  public string? Country { get; set; } = Names.Egypt;
  public string? Governorate { get; set; }
  public string? City { get; set; }
  public string? Street { get; set; }
  public string? BuildingNumber { get; set; }
}

/// <summary>The company's own tax details. The page both shows and sends them.</summary>
public class TaxProfile
{
  public bool ChargesVat { get; set; }
  public decimal StandardRate { get; set; }
  public bool IsShippingVatable { get; set; }
  public string? CompanyName { get; set; }
  public string? RegistrationNumber { get; set; }
  public string? BranchId { get; set; }
  public string? ActivityCode { get; set; }
  public string? Governorate { get; set; }
  public string? City { get; set; }
  public string? Street { get; set; }
  public string? BuildingNumber { get; set; }
  public string? BookItemCode { get; set; }
  public string? ShippingItemCode { get; set; }
  public decimal NationalIdThreshold { get; set; }

  /// <summary>NotConfigured, Test or Production. The server's settings decide it, not this page.</summary>
  public string ElectronicInvoicing { get; set; } = "";
  public bool IssuesReceipts { get; set; }

  /// <summary>Like <see cref="ElectronicInvoicing"/>, for the point of sale.</summary>
  public string ElectronicReceipts { get; set; } = "";
}

public static class Names
{
  public const string BaseCurrency = "EGP";
  public const string Egypt = "EG";
  public static readonly string[] CustomerTypes = ["Bookstore", "Library", "Individual"];
  public static readonly string[] TaxpayerTypes = ["Business", "Person", "Foreigner"];
  public static readonly string[] PaymentMethods = ["Cash", "BankTransfer", "Card", "Cheque", "MobileWallet"];
  public static readonly string[] ShareBases = ["SalePrice", "CoverPrice"];
  public static readonly string[] StaffRoles =
    ["Administrator", "Manager", "CatalogEditor", "Sales", "Warehouse", "Accountant"];
  public static readonly string[] ActivitySubjects =
    ["Order", "Invoice", "Book", "Publisher", "PurchaseOrder", "Category", "Customer", "ExchangeRate", "TaxSettings", "Staff"];
  public static readonly string[] OrderStatuses =
    ["Pending", "Confirmed", "PartiallyShipped", "Shipped", "Delivered", "Cancelled"];
  public static readonly string[] ShipmentStatuses = ["Preparing", "Shipped", "Delivered", "Cancelled"];
  public static readonly string[] ReturnStatuses = ["Requested", "Received", "Cancelled"];
  public static readonly string[] PurchaseOrderStatuses =
    ["Draft", "Sent", "PartiallyReceived", "Received", "Closed", "Cancelled"];
  public static readonly string[] ReturnReasons = ["Unsold", "Damaged", "WrongBook", "ChangedMind", "Other"];
  public const string StockCorrection = "Correction";
  public static readonly string[] StockAdjustmentReasons = ["Damaged", "Lost", StockCorrection];
  public static readonly string[] StockPlaces = ["Warehouse", "Publisher"];
  public static readonly string[] StockReasons =
    ["Opening", "OrderConfirmed", "OrderCancelled", "CustomerReturn", "ReceivedFromPublisher", "ReturnedToPublisher",
      "PublisherReport", "Count", .. StockAdjustmentReasons];
  public static readonly string[] InvoiceStatuses = ["Unpaid", "PartiallyPaid", "Paid", "Void"];
}
