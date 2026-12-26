using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.WebUtilities;

namespace BookStore.Admin.Api;

/// <summary>The store's work and its staff, as the signed-in person.</summary>
public class StoreApi(HttpClient http, AuthenticationStateProvider authentication)
  : StaffApiClient(http, authentication)
{
  /// <summary>The largest picture that the API takes: 10 MB.</summary>
  public const int MaxCoverSize = 10 * 1024 * 1024;

  public Task<PagedList<Publisher>> ListPublishersAsync(string? search, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<Publisher>>(Url("/Publishers", page, perPage, ("search", search)), ct);

  public Task<Publisher> GetPublisherAsync(int id, CancellationToken ct = default) =>
    GetAsync<Publisher>($"/Publishers/{id}", ct);

  public Task CreatePublisherAsync(string name) => CreateAsync("/Publishers", new { name });

  public Task RenamePublisherAsync(int id, string name) => SendAsync(HttpMethod.Put, $"/Publishers/{id}", new { name });

  public Task<PagedList<BookSeries>> ListSeriesAsync(int? publisherId, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<BookSeries>>(Url("/Series", page, perPage, ("publisherId", publisherId?.ToString())), ct);

  public Task CreateSeriesAsync(int publisherId, SeriesInput series) =>
    CreateAsync("/Series", new { publisherId, series.Name, series.CategoryIds });

  public Task UpdateSeriesAsync(int id, SeriesInput series) => SendAsync(HttpMethod.Put, $"/Series/{id}", series);

  public Task<IReadOnlyList<Category>> ListCategoriesAsync(CancellationToken ct = default) =>
    GetAsync<IReadOnlyList<Category>>("/Categories", ct);

  public Task CreateCategoryAsync(string name) => CreateAsync("/Categories", new { name });

  public Task RenameCategoryAsync(int id, string name) => SendAsync(HttpMethod.Put, $"/Categories/{id}", new { name });

  public Task DeleteCategoryAsync(int id) => SendAsync(HttpMethod.Delete, $"/Categories/{id}");

  public Task<PagedList<Book>> ListBooksAsync(string? search, int? categoryId, bool onlyActive, int page, int perPage,
    CancellationToken ct = default) =>
    GetAsync<PagedList<Book>>(
      Url("/Books", page, perPage, ("search", search), ("categoryId", categoryId?.ToString()),
        ("only_active", onlyActive ? "true" : null)), ct);

  /// <summary>Unlike the list, it has the description.</summary>
  public Task<Book> GetBookAsync(int id, CancellationToken ct = default) => GetAsync<Book>($"/Books/{id}", ct);

  public Task<int> CreateBookAsync(BookInput book) => CreateAsync("/Books", book);

  public Task UpdateBookAsync(int id, BookInput book) => SendAsync(HttpMethod.Put, $"/Books/{id}", book);

  public async Task SetBookCoverAsync(int bookId, IBrowserFile file)
  {
    // Read first: a request that is sent again after a failure needs the file again.
    using var bytes = new MemoryStream();
    await using (var stream = file.OpenReadStream(MaxCoverSize)) await stream.CopyToAsync(bytes);

    using var form = new MultipartFormDataContent { { new ByteArrayContent(bytes.ToArray()), "file", "cover" } };
    await SendAsync(HttpMethod.Put, $"/Books/{bookId}/Cover", form);
  }

  public Task RemoveBookCoverAsync(int bookId) => SendAsync(HttpMethod.Delete, $"/Books/{bookId}/Cover");

  public Task<PagedList<InventoryItem>> ListInventoryAsync(string? search, int? publisherId, bool onlyLow, int page,
    int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<InventoryItem>>(Url("/Inventory", page, perPage, ("search", search),
      ("publisherId", publisherId?.ToString()), ("only_low", onlyLow ? "true" : null)), ct);

  public Task<PagedList<PublisherInventory>> ListPublisherInventoryAsync(string? search, int page, int perPage,
    CancellationToken ct = default) =>
    GetAsync<PagedList<PublisherInventory>>(Url("/Inventory/Publishers", page, perPage, ("search", search)), ct);

  public Task<PagedList<StockMovement>> ListStockMovementsAsync(int? bookId, int? publisherId, string? place,
    string? reason, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<StockMovement>>(Url("/Inventory/Movements", page, perPage, ("bookId", bookId?.ToString()),
      ("publisherId", publisherId?.ToString()), ("place", place), ("reason", reason)), ct);

  public Task AdjustStockAsync(int bookId, StockAdjustment adjustment) =>
    SendAsync(HttpMethod.Post, $"/Books/{bookId}/StockAdjustments", adjustment);

  public Task CountStockAsync(int bookId, StockCount count) =>
    SendAsync(HttpMethod.Post, $"/Books/{bookId}/StockCounts", count);

  public Task SetLowStockLevelAsync(int bookId, LowStockLevel level) =>
    SendAsync(HttpMethod.Put, $"/Books/{bookId}/LowStockLevel", level);

  public Task ReceiveFromPublisherAsync(int publisherId, PublisherStockInput books) =>
    SendAsync(HttpMethod.Post, $"/Publishers/{publisherId}/Deliveries", books);

  public Task ReturnToPublisherAsync(int publisherId, PublisherStockInput books) =>
    SendAsync(HttpMethod.Post, $"/Publishers/{publisherId}/BooksSentBack", books);

  public Task ReportPublisherStockAsync(int publisherId, PublisherStockInput books) =>
    SendAsync(HttpMethod.Put, $"/Publishers/{publisherId}/Stock", books);

  public Task<PagedList<PurchaseOrderSummary>> ListPurchaseOrdersAsync(string? status, int? publisherId, bool onlyOpen,
    int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<PurchaseOrderSummary>>(Url("/PurchaseOrders", page, perPage, ("status", status),
      ("publisherId", publisherId?.ToString()), ("only_open", onlyOpen ? "true" : null)), ct);

  public Task<PurchaseOrder> GetPurchaseOrderAsync(int id, CancellationToken ct = default) =>
    GetAsync<PurchaseOrder>($"/PurchaseOrders/{id}", ct);

  public Task<int> CreatePurchaseOrderAsync(int publisherId, PurchaseOrderInput order) =>
    CreateAsync("/PurchaseOrders", new { publisherId, order.Items, order.Notes });

  public Task ChangePurchaseOrderAsync(int id, PurchaseOrderInput order) =>
    SendAsync(HttpMethod.Put, $"/PurchaseOrders/{id}", order);

  public Task MarkPurchaseOrderSentAsync(int id, PurchaseOrderDispatch dispatch) =>
    SendAsync(HttpMethod.Post, $"/PurchaseOrders/{id}/Send", dispatch);

  public Task ReceivePurchaseOrderAsync(int id, PublisherStockInput delivery) =>
    SendAsync(HttpMethod.Post, $"/PurchaseOrders/{id}/Deliveries", delivery);

  public Task CancelPurchaseOrderAsync(int id) => SendAsync(HttpMethod.Post, $"/PurchaseOrders/{id}/Cancel");

  public Task<PagedList<Customer>> ListCustomersAsync(string? search, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<Customer>>(Url("/Customers", page, perPage, ("search", search)), ct);

  public Task CreateCustomerAsync(CustomerInput customer) => CreateAsync("/Customers", customer);

  public Task UpdateCustomerAsync(int id, CustomerInput customer) =>
    SendAsync(HttpMethod.Put, $"/Customers/{id}", customer);

  public Task SetCustomerTaxDetailsAsync(int id, CustomerTaxInput details) =>
    SendAsync(HttpMethod.Put, $"/Customers/{id}/TaxDetails", details);

  public Task<IReadOnlyList<ExchangeRate>> ListExchangeRatesAsync(CancellationToken ct = default) =>
    GetAsync<IReadOnlyList<ExchangeRate>>("/ExchangeRates", ct);

  public Task SetExchangeRateAsync(string currency, decimal rateToBase) =>
    SendAsync(HttpMethod.Put, $"/ExchangeRates/{currency}", new { rateToBase });

  public Task<PagedList<OrderSummary>> ListOrdersAsync(string? status, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<OrderSummary>>(Url("/Orders", page, perPage, ("status", status)), ct);

  public Task<Order> GetOrderAsync(int id, CancellationToken ct = default) => GetAsync<Order>($"/Orders/{id}", ct);

  public Task<int> CreateOrderAsync(NewOrder order) => CreateAsync("/Orders", order);

  public Task ConfirmOrderAsync(int id) => SendAsync(HttpMethod.Post, $"/Orders/{id}/Confirm");

  public Task CancelOrderAsync(int id) => SendAsync(HttpMethod.Post, $"/Orders/{id}/Cancel");

  public Task CreateShipmentAsync(int orderId, IReadOnlyList<BookQuantity> items) =>
    CreateAsync($"/Orders/{orderId}/Shipments", new { items });

  public Task<PagedList<Shipment>> ListShipmentsAsync(string? status, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<Shipment>>(Url("/Shipments", page, perPage, ("status", status)), ct);

  public Task ShipAsync(int shipmentId, ShipmentDispatch dispatch) =>
    SendAsync(HttpMethod.Post, $"/Shipments/{shipmentId}/Ship", dispatch);

  public Task DeliverAsync(int shipmentId) => SendAsync(HttpMethod.Post, $"/Shipments/{shipmentId}/Deliver");

  public Task CancelShipmentAsync(int shipmentId) => SendAsync(HttpMethod.Post, $"/Shipments/{shipmentId}/Cancel");

  public Task OpenReturnAsync(int orderId, NewReturn customerReturn) =>
    CreateAsync($"/Orders/{orderId}/Returns", customerReturn);

  public Task<PagedList<CustomerReturn>> ListReturnsAsync(string? status, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<CustomerReturn>>(Url("/Returns", page, perPage, ("status", status)), ct);

  public Task ReceiveReturnAsync(int returnId, IReadOnlyList<ReceivedCopies> items) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/Receive", new { items });

  public Task CancelReturnAsync(int returnId) => SendAsync(HttpMethod.Post, $"/Returns/{returnId}/Cancel");

  public Task<PagedList<InvoiceSummary>> ListInvoicesAsync(string? status, bool onlyRefundDue,
    bool onlyReceiptProblems, int page, int perPage,
    CancellationToken ct = default) =>
    GetAsync<PagedList<InvoiceSummary>>(
      Url("/Invoices", page, perPage, ("status", status), ("only_refund_due", onlyRefundDue ? "true" : null),
        ("only_receipt_problems", onlyReceiptProblems ? "true" : null)), ct);

  public Task<Invoice> GetInvoiceAsync(int id, CancellationToken ct = default) => GetAsync<Invoice>($"/Invoices/{id}", ct);

  public Task RecordPaymentAsync(int invoiceId, PaymentInput payment) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/Payments", payment);

  public Task RefundAsync(int invoiceId, PaymentInput refund) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/Refunds", refund);

  public Task SendElectronicInvoiceAsync(int invoiceId) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/ElectronicInvoice");

  public Task RefreshElectronicInvoiceAsync(int invoiceId) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/ElectronicInvoice/Refresh");

  public Task CancelElectronicInvoiceAsync(int invoiceId, string reason) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/ElectronicInvoice/Cancel", new { reason });

  public Task SendCreditNoteAsync(int returnId) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/ElectronicCreditNote");

  public Task RefreshCreditNoteAsync(int returnId) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/ElectronicCreditNote/Refresh");

  public Task CancelCreditNoteAsync(int returnId, string reason) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/ElectronicCreditNote/Cancel", new { reason });

  public Task SendSaleReceiptAsync(int invoiceId) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/ElectronicReceipt");

  public Task RefreshSaleReceiptAsync(int invoiceId) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/ElectronicReceipt/Refresh");

  public Task SendReturnReceiptAsync(int returnId) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/ElectronicReceipt");

  public Task RefreshReturnReceiptAsync(int returnId) =>
    SendAsync(HttpMethod.Post, $"/Returns/{returnId}/ElectronicReceipt/Refresh");

  public Task<TaxProfile> GetTaxProfileAsync(CancellationToken ct = default) => GetAsync<TaxProfile>("/Tax/Profile", ct);

  public Task UpdateTaxProfileAsync(TaxProfile profile) => SendAsync(HttpMethod.Put, "/Tax/Profile", profile);

  public Task<VatReport> GetVatReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
    GetAsync<VatReport>(Url("/Tax/VatReport", from, to), ct);

  public Task<SalesReport> GetSalesReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
    GetAsync<SalesReport>(Url("/Sales/Report", from, to), ct);

  public Task<PagedList<PublisherBalance>> ListPublisherBalancesAsync(string? search, int page, int perPage,
    CancellationToken ct = default) =>
    GetAsync<PagedList<PublisherBalance>>(Url("/Publishers/Balances", page, perPage, ("search", search)), ct);

  public Task<PublisherStatement> GetPublisherStatementAsync(int publisherId, DateOnly from, DateOnly to,
    CancellationToken ct = default) =>
    GetAsync<PublisherStatement>(Url($"/Publishers/{publisherId}/Statement", from, to), ct);

  public Task SetPayoutTermsAsync(int publisherId, PayoutTerms terms) =>
    SendAsync(HttpMethod.Put, $"/Publishers/{publisherId}/PayoutTerms", terms);

  public Task RecordPayoutAsync(int publisherId, PayoutInput payout) =>
    CreateAsync($"/Publishers/{publisherId}/Payouts", payout);

  public Task CancelPayoutAsync(int id) => SendAsync(HttpMethod.Post, $"/Payouts/{id}/Cancel");

  public Task<PagedList<StaffMember>> ListStaffAsync(string? search, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<StaffMember>>(Url("/Staff", page, perPage, ("search", search)), ct);

  public Task CreateStaffAsync(StaffInput staff) => CreateAsync("/Staff", staff);

  public Task UpdateStaffAsync(int id, StaffInput staff) =>
    SendAsync(HttpMethod.Put, $"/Staff/{id}", new { staff.Name, staff.Email, staff.Roles, staff.IsActive });

  public Task ResetStaffPasswordAsync(int id, string temporaryPassword) =>
    SendAsync(HttpMethod.Post, $"/Staff/{id}/ResetPassword", new { temporaryPassword });

  public Task<PagedList<ActivityItem>> ListActivityAsync(int? staffId, string? subject, string? search, DateOnly? from,
    DateOnly? to, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<ActivityItem>>(Url("/Activity", page, perPage, ("staff_id", staffId?.ToString()),
      ("subject", subject), ("search", search), ("from", from?.ToString("O")), ("to", to?.ToString("O"))), ct);

  public Task<IReadOnlyList<ActivityPerson>> ListActivityPeopleAsync(CancellationToken ct = default) =>
    GetAsync<IReadOnlyList<ActivityPerson>>("/Activity/People", ct);

  private static string Url(string path, DateOnly from, DateOnly to) =>
    QueryHelpers.AddQueryString(path, new Dictionary<string, string?>
    {
      ["from"] = from.ToString("O"),
      ["to"] = to.ToString("O")
    });

  private static string Url(string path, int page, int perPage, params (string Name, string? Value)[] filters)
  {
    var query = filters.Where(f => !string.IsNullOrWhiteSpace(f.Value)).ToDictionary(f => f.Name, f => f.Value);
    query["page"] = page.ToString();
    query["per_page"] = perPage.ToString();
    return QueryHelpers.AddQueryString(path, query);
  }
}
