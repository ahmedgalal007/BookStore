using System.Globalization;
using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Books;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Customers;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.ExchangeRates;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using BookStore.UseCases.Tax;

namespace BookStore.Infrastructure.Activity;

/// <summary>
/// How a command appears in the activity log. A new command for staff needs a line in <see cref="_all"/>, and its
/// name needs a text in Admin's resources. Never add a password or token, or a customer's contact details or tax
/// numbers: people who may read the log may not be allowed to see those.
/// </summary>
/// <param name="Name">Such as "order.confirmed".</param>
/// <param name="Subject">One of <see cref="ActivitySubjects"/>.</param>
/// <param name="FindSubjectIdAsync">Runs just before the command's changes are saved.</param>
/// <param name="GetCreatedId">Reads the subject's ID from the command's result, when the command creates it.</param>
/// <param name="GetDetails">What the command was about. Changes to the subject itself are added by themselves.</param>
internal record StaffAction(string Name, string Subject, Func<object, AppDbContext, ValueTask<int?>> FindSubjectIdAsync,
  Func<object, int>? GetCreatedId, Func<object, AppDbContext, IEnumerable<ActivityDetail>> GetDetails)
{
  /// <summary>Saving these always writes something, so only their details tell whether anything changed.</summary>
  public bool NeedsDetails { get; private init; }

  private static readonly Dictionary<Type, StaffAction> _all = new()
  {
    [typeof(CreateOrderCommand)] = Creates<CreateOrderCommand, OrderId>("order.created", ActivitySubjects.Order,
      id => id.Value, (_, db) => [Money("Total", Tracked<Order>(db).Total, Tracked<Order>(db).Currency)]),
    [typeof(ConfirmOrderCommand)] = On<ConfirmOrderCommand>("order.confirmed", ActivitySubjects.Order,
      c => c.OrderId.Value),
    [typeof(CancelOrderCommand)] = On<CancelOrderCommand>("order.cancelled", ActivitySubjects.Order,
      c => c.OrderId.Value),

    [typeof(CreateShipmentCommand)] = On<CreateShipmentCommand>("shipment.prepared", ActivitySubjects.Order,
      c => c.OrderId.Value, (_, db) => [Number("Copies", Tracked<Shipment>(db).Lines.Sum(line => line.Quantity))]),
    [typeof(ShipShipmentCommand)] = OnShipment<ShipShipmentCommand>("shipment.shipped", c => c.ShipmentId,
      c => [Text("Carrier", c.Carrier)]),
    [typeof(DeliverShipmentCommand)] = OnShipment<DeliverShipmentCommand>("shipment.delivered", c => c.ShipmentId),
    [typeof(CancelShipmentCommand)] = OnShipment<CancelShipmentCommand>("shipment.cancelled", c => c.ShipmentId),

    [typeof(OpenReturnCommand)] = On<OpenReturnCommand>("return.opened", ActivitySubjects.Order, c => c.OrderId.Value,
      (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity)), Text("ReturnReason", c.Reason.Name)]),
    [typeof(ReceiveReturnCommand)] = OnReturn<ReceiveReturnCommand>("return.received", c => c.ReturnId,
      c => [Number("ReturnRestocked", c.Received.Sum(copies => copies.Restocked)),
        Number("ReturnDamaged", c.Received.Sum(copies => copies.Damaged))]),
    [typeof(CancelReturnCommand)] = OnReturn<CancelReturnCommand>("return.cancelled", c => c.ReturnId),
    [typeof(SendElectronicCreditNoteCommand)] = OnReturn<SendElectronicCreditNoteCommand>("credit_note.sent",
      c => c.ReturnId),
    [typeof(CancelElectronicCreditNoteCommand)] = OnReturn<CancelElectronicCreditNoteCommand>("credit_note.cancelled",
      c => c.ReturnId, c => [Text("Reason", c.Reason)]),
    [typeof(SendReturnReceiptCommand)] = OnReturn<SendReturnReceiptCommand>("return_receipt.sent", c => c.ReturnId),

    [typeof(RecordPaymentCommand)] = On<RecordPaymentCommand>("payment.recorded", ActivitySubjects.Invoice,
      c => c.InvoiceId.Value, (c, db) => Payment(c.Amount, c.Method, Tracked<Invoice>(db).Currency)),
    [typeof(RefundPaymentCommand)] = On<RefundPaymentCommand>("payment.refunded", ActivitySubjects.Invoice,
      c => c.InvoiceId.Value, (c, db) => Payment(c.Amount, c.Method, Tracked<Invoice>(db).Currency)),
    [typeof(SendElectronicInvoiceCommand)] = On<SendElectronicInvoiceCommand>("einvoice.sent",
      ActivitySubjects.Invoice, c => c.InvoiceId.Value),
    [typeof(CancelElectronicInvoiceCommand)] = On<CancelElectronicInvoiceCommand>("einvoice.cancelled",
      ActivitySubjects.Invoice, c => c.InvoiceId.Value, (c, _) => [Text("Reason", c.Reason)]),
    [typeof(SendSaleReceiptCommand)] = On<SendSaleReceiptCommand>("receipt.sent", ActivitySubjects.Invoice,
      c => c.InvoiceId.Value),

    [typeof(CreateBookCommand)] = Creates<CreateBookCommand, BookId>("book.added", ActivitySubjects.Book,
      id => id.Value),
    [typeof(UpdateBookCommand)] = On<UpdateBookCommand>("book.changed", ActivitySubjects.Book, c => c.BookId.Value,
      (_, db) => ChangedCategories(db)),
    [typeof(SetBookCoverCommand)] = On<SetBookCoverCommand>("book.cover_changed", ActivitySubjects.Book,
      c => c.BookId.Value),
    [typeof(RemoveBookCoverCommand)] = On<RemoveBookCoverCommand>("book.cover_removed", ActivitySubjects.Book,
      c => c.BookId.Value),
    [typeof(AdjustStockCommand)] = On<AdjustStockCommand>("stock.adjusted", ActivitySubjects.Book, c => c.BookId.Value,
      (c, _) => [Text("StockReason", c.Reason.Name)]),
    [typeof(CountStockCommand)] = On<CountStockCommand>("stock.counted", ActivitySubjects.Book, c => c.BookId.Value),
    [typeof(SetLowStockLevelCommand)] = On<SetLowStockLevelCommand>("stock.low_level_set", ActivitySubjects.Book,
      c => c.BookId.Value),
    [typeof(ReceiveFromPublisherCommand)] = On<ReceiveFromPublisherCommand>("stock.received", ActivitySubjects.Publisher,
      c => c.PublisherId.Value, (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity)), .. Note(c.Note)]),
    [typeof(ReturnToPublisherCommand)] = On<ReturnToPublisherCommand>("stock.sent_back", ActivitySubjects.Publisher,
      c => c.PublisherId.Value, (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity)), .. Note(c.Note)]),
    [typeof(ReportPublisherStockCommand)] = On<ReportPublisherStockCommand>("stock.publisher_reported",
      ActivitySubjects.Publisher, c => c.PublisherId.Value, (c, _) => [Number("Books", c.Items.Count), .. Note(c.Note)]),

    [typeof(CreatePurchaseOrderCommand)] = Creates<CreatePurchaseOrderCommand, PurchaseOrderId>(
      "purchase_order.created", ActivitySubjects.PurchaseOrder, id => id.Value,
      (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity))]),
    [typeof(ChangePurchaseOrderCommand)] = On<ChangePurchaseOrderCommand>("purchase_order.changed",
      ActivitySubjects.PurchaseOrder, c => c.PurchaseOrderId.Value,
      (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity))]),
    [typeof(MarkPurchaseOrderSentCommand)] = On<MarkPurchaseOrderSentCommand>("purchase_order.sent",
      ActivitySubjects.PurchaseOrder, c => c.PurchaseOrderId.Value,
      (c, _) => c.ExpectedOn is { } day ? [Text("ExpectedOn", day.ToString("O"))] : []),
    [typeof(ReceivePurchaseOrderCommand)] = On<ReceivePurchaseOrderCommand>("purchase_order.received",
      ActivitySubjects.PurchaseOrder, c => c.PurchaseOrderId.Value,
      (c, _) => [Number("Copies", c.Items.Sum(item => item.Quantity)), .. Note(c.Note)]),
    [typeof(CancelPurchaseOrderCommand)] = On<CancelPurchaseOrderCommand>("purchase_order.cancelled",
      ActivitySubjects.PurchaseOrder, c => c.PurchaseOrderId.Value),

    [typeof(CreatePublisherCommand)] = Creates<CreatePublisherCommand, PublisherId>("publisher.added",
      ActivitySubjects.Publisher, id => id.Value),
    [typeof(RenamePublisherCommand)] = On<RenamePublisherCommand>("publisher.renamed", ActivitySubjects.Publisher,
      c => c.PublisherId.Value),
    [typeof(CreateBookSeriesCommand)] = On<CreateBookSeriesCommand>("series.added", ActivitySubjects.Publisher,
      c => c.PublisherId.Value, (c, _) => [Text("Series", c.Name.Trim())]),
    [typeof(UpdateBookSeriesCommand)] = new("series.changed", ActivitySubjects.Publisher,
      (_, db) => new(Tracked<BookSeries>(db).PublisherId.Value), null,
      (_, db) => [SeriesName(db), .. ChangedCategories(db)]),
    [typeof(SetPayoutTermsCommand)] = On<SetPayoutTermsCommand>("payout_terms.changed", ActivitySubjects.Publisher,
      c => c.PublisherId.Value),
    [typeof(RecordPayoutCommand)] = On<RecordPayoutCommand>("payout.recorded", ActivitySubjects.Publisher,
      c => c.PublisherId.Value, (c, _) =>
        [.. Payment(c.Amount, c.Method, Currency.Base), Text("PaidOn", c.PaidOn.ToString("O"))]),
    [typeof(CancelPayoutCommand)] = new("payout.cancelled", ActivitySubjects.Publisher,
      (_, db) => new(Tracked<Payout>(db).PublisherId.Value), null,
      (_, db) => Payment(Tracked<Payout>(db).Amount, Tracked<Payout>(db).Method, Currency.Base)),

    [typeof(CreateCategoryCommand)] = Creates<CreateCategoryCommand, CategoryId>("category.added",
      ActivitySubjects.Category, id => id.Value),
    [typeof(RenameCategoryCommand)] = On<RenameCategoryCommand>("category.renamed", ActivitySubjects.Category,
      c => c.CategoryId.Value),
    [typeof(DeleteCategoryCommand)] = On<DeleteCategoryCommand>("category.deleted", ActivitySubjects.Category,
      c => c.CategoryId.Value),

    [typeof(CreateCustomerCommand)] = Creates<CreateCustomerCommand, CustomerId>("customer.added",
      ActivitySubjects.Customer, id => id.Value),
    [typeof(UpdateCustomerCommand)] = On<UpdateCustomerCommand>("customer.changed", ActivitySubjects.Customer,
      c => c.CustomerId.Value),
    [typeof(SetCustomerTaxDetailsCommand)] = On<SetCustomerTaxDetailsCommand>("customer.tax_details_changed",
      ActivitySubjects.Customer, c => c.CustomerId.Value),

    [typeof(SetExchangeRateCommand)] = On<SetExchangeRateCommand>("exchange_rate.set", ActivitySubjects.ExchangeRate,
      _ => null),
    [typeof(UpdateTaxProfileCommand)] = On<UpdateTaxProfileCommand>("tax_settings.changed",
      ActivitySubjects.TaxSettings, _ => null, (_, db) => HasNewAddress(db) ? [new("Address", null, null)] : [])
      with { NeedsDetails = true },

    [typeof(CreateStaffMemberCommand)] = Creates<CreateStaffMemberCommand, int>("staff.added", ActivitySubjects.Staff,
      id => id, (c, _) => [Text("Roles", string.Join(", ", c.Roles.Distinct()))]),
    [typeof(UpdateStaffMemberCommand)] = On<UpdateStaffMemberCommand>("staff.changed", ActivitySubjects.Staff,
      c => c.StaffId) with { NeedsDetails = true },
    [typeof(ResetStaffPasswordCommand)] = On<ResetStaffPasswordCommand>("staff.password_reset", ActivitySubjects.Staff,
      c => c.StaffId),
    [typeof(ChangePasswordCommand)] = On<ChangePasswordCommand>("staff.password_changed", ActivitySubjects.Staff,
      c => c.StaffId)
  };

  public static IReadOnlyDictionary<Type, StaffAction> All => _all;

  public static StaffAction? Find(object command) => _all.GetValueOrDefault(command.GetType());

  private static StaffAction On<TCommand>(string name, string subject, Func<TCommand, int?> getSubjectId,
    Func<TCommand, AppDbContext, IEnumerable<ActivityDetail>>? getDetails = null) =>
    new(name, subject, (command, _) => new(getSubjectId((TCommand)command)), null, Untyped(getDetails));

  private static StaffAction Creates<TCommand, TId>(string name, string subject, Func<TId, int> getValue,
    Func<TCommand, AppDbContext, IEnumerable<ActivityDetail>>? getDetails = null) =>
    new(name, subject, (_, _) => new((int?)null), id => getValue((TId)id), Untyped(getDetails));

  private static StaffAction OnShipment<TCommand>(string name, Func<TCommand, ShipmentId> getId,
    Func<TCommand, IEnumerable<ActivityDetail>>? getDetails = null) =>
    new(name, ActivitySubjects.Order,
      async (command, db) => (await db.Shipments.FindAsync(getId((TCommand)command)))?.OrderId.Value, null,
      (command, _) => [Text("Shipment", DocumentNumber.ForShipment(getId((TCommand)command).Value)),
        .. getDetails?.Invoke((TCommand)command) ?? []]);

  private static StaffAction OnReturn<TCommand>(string name, Func<TCommand, CustomerReturnId> getId,
    Func<TCommand, IEnumerable<ActivityDetail>>? getDetails = null) =>
    new(name, ActivitySubjects.Order,
      async (command, db) => (await db.CustomerReturns.FindAsync(getId((TCommand)command)))?.OrderId.Value, null,
      (command, _) => [Text("Return", DocumentNumber.ForReturn(getId((TCommand)command).Value)),
        .. getDetails?.Invoke((TCommand)command) ?? []]);

  private static Func<object, AppDbContext, IEnumerable<ActivityDetail>> Untyped<TCommand>(
    Func<TCommand, AppDbContext, IEnumerable<ActivityDetail>>? getDetails) =>
    (command, db) => getDetails?.Invoke((TCommand)command, db) ?? [];

  /// <summary>The only one that the command's handler loaded or created.</summary>
  private static T Tracked<T>(AppDbContext db) where T : class => db.ChangeTracker.Entries<T>().Single().Entity;

  /// <summary>Which categories a book or series is in isn't among its own fields.</summary>
  private static ActivityDetail[] ChangedCategories(AppDbContext db) =>
    db.ChangeTracker.Entries<CategoryLink>().Any(entry => entry.State != EntityState.Unchanged)
      ? [new("Categories", null, null)]
      : [];

  /// <summary>Which series it is, with the old name too if that changed.</summary>
  private static ActivityDetail SeriesName(AppDbContext db)
  {
    var name = db.ChangeTracker.Entries<BookSeries>().Single().Property(series => series.Name);
    return new("Series", name.IsModified ? name.OriginalValue : null, name.CurrentValue);
  }

  /// <summary>Saving the tax settings replaces the address, also with an equal one.</summary>
  private static bool HasNewAddress(AppDbContext db)
  {
    var addresses = db.ChangeTracker.Entries<PostalAddress>().ToLookup(entry => entry.State == EntityState.Deleted,
      entry => entry.Entity);
    return addresses[true].SingleOrDefault() is { } old && addresses[false].SingleOrDefault() != old;
  }

  private static ActivityDetail[] Payment(decimal amount, PaymentMethod method, Currency currency) =>
    [Money("Amount", amount, currency), Text("PaymentMethod", method.Name)];

  private static ActivityDetail Money(string field, decimal amount, Currency currency) =>
    Text(field, ActivityFields.Money(amount, currency));

  private static ActivityDetail Number(string field, int number) =>
    Text(field, number.ToString(CultureInfo.InvariantCulture));

  private static ActivityDetail[] Note(string? note) =>
    string.IsNullOrWhiteSpace(note) ? [] : [Text("Notes", note.Trim())];

  private static ActivityDetail Text(string field, string text) => new(field, null, text);
}
