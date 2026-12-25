using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace BookStore.Admin.Api;

/// <summary>Calls the BookStore API. Every failure is an <see cref="ApiException"/>.</summary>
public class StoreApi(HttpClient http)
{
  public Task<PagedList<Publisher>> ListPublishersAsync(string? search, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<Publisher>>(Url("/Publishers", page, perPage, ("search", search)), ct);

  public Task CreatePublisherAsync(string name) => CreateAsync("/Publishers", new { name });

  public Task RenamePublisherAsync(int id, string name) => SendAsync(HttpMethod.Put, $"/Publishers/{id}", new { name });

  public Task<PagedList<BookSeries>> ListSeriesAsync(int? publisherId, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<BookSeries>>(Url("/Series", page, perPage, ("publisherId", publisherId?.ToString())), ct);

  public Task CreateSeriesAsync(int publisherId, string name) => CreateAsync("/Series", new { publisherId, name });

  public Task<PagedList<Book>> ListBooksAsync(string? search, bool onlyActive, int page, int perPage,
    CancellationToken ct = default) =>
    GetAsync<PagedList<Book>>(
      Url("/Books", page, perPage, ("search", search), ("only_active", onlyActive ? "true" : null)), ct);

  public Task CreateBookAsync(BookInput book) => CreateAsync("/Books", book);

  public Task UpdateBookAsync(int id, BookInput book) => SendAsync(HttpMethod.Put, $"/Books/{id}", book);

  public Task AdjustStockAsync(int bookId, int change) =>
    SendAsync(HttpMethod.Post, $"/Books/{bookId}/StockAdjustments", new { change });

  public Task<PagedList<Customer>> ListCustomersAsync(string? search, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<Customer>>(Url("/Customers", page, perPage, ("search", search)), ct);

  public Task CreateCustomerAsync(CustomerInput customer) => CreateAsync("/Customers", customer);

  public Task UpdateCustomerAsync(int id, CustomerInput customer) =>
    SendAsync(HttpMethod.Put, $"/Customers/{id}", customer);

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

  public Task<PagedList<InvoiceSummary>> ListInvoicesAsync(string? status, int page, int perPage, CancellationToken ct = default) =>
    GetAsync<PagedList<InvoiceSummary>>(Url("/Invoices", page, perPage, ("status", status)), ct);

  public Task<Invoice> GetInvoiceAsync(int id, CancellationToken ct = default) => GetAsync<Invoice>($"/Invoices/{id}", ct);

  public Task RecordPaymentAsync(int invoiceId, PaymentInput payment) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/Payments", payment);

  public Task RefundAsync(int invoiceId, PaymentInput refund) =>
    SendAsync(HttpMethod.Post, $"/Invoices/{invoiceId}/Refunds", refund);

  public Task<SalesReport> GetSalesReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
    GetAsync<SalesReport>(QueryHelpers.AddQueryString("/Sales/Report", new Dictionary<string, string?>
    {
      ["from"] = from.ToString("O"),
      ["to"] = to.ToString("O")
    }), ct);

  private static string Url(string path, int page, int perPage, params (string Name, string? Value)[] filters)
  {
    var query = filters.Where(f => !string.IsNullOrWhiteSpace(f.Value)).ToDictionary(f => f.Name, f => f.Value);
    query["page"] = page.ToString();
    query["per_page"] = perPage.ToString();
    return QueryHelpers.AddQueryString(path, query);
  }

  private Task<T> GetAsync<T>(string url, CancellationToken ct) => SendAsync<T>(HttpMethod.Get, url, null, ct);

  private async Task<int> CreateAsync(string url, object body) =>
    (await SendAsync<CreatedItem>(HttpMethod.Post, url, body)).Id;

  private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct = default)
  {
    using var response = await SendRequestAsync(method, url, body, ct);
    return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new ApiException(ApiException.Unavailable);
  }

  private async Task SendAsync(HttpMethod method, string url, object? body = null)
  {
    using var response = await SendRequestAsync(method, url, body, CancellationToken.None);
  }

  private async Task<HttpResponseMessage> SendRequestAsync(HttpMethod method, string url, object? body, CancellationToken ct)
  {
    using var request = new HttpRequestMessage(method, url);
    if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

    HttpResponseMessage response;
    try
    {
      response = await http.SendAsync(request, ct);
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      throw new ApiException(ApiException.Unavailable, ex);
    }

    if (response.IsSuccessStatusCode) return response;

    using (response)
    {
      throw new ApiException(await ReadErrorCodeAsync(response, ct));
    }
  }

  private static async Task<string> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken ct)
  {
    if (response.StatusCode == HttpStatusCode.NotFound) return ApiException.NotFound;
    if ((int)response.StatusCode >= 500) return ApiException.Unavailable;

    try
    {
      var problem = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
      if (problem.TryGetProperty("code", out var code)) return code.GetString() ?? ApiException.InvalidInput;
    }
    catch (JsonException)
    {
      // Not a problem document, so there is no code to translate.
    }

    return ApiException.InvalidInput;
  }
}

/// <summary>The code has a translation in the resources, as "Error_" and the code.</summary>
public class ApiException(string code, Exception? inner = null) : Exception($"The API call failed: {code}", inner)
{
  public const string Unavailable = "unavailable";
  public const string NotFound = "not_found";
  public const string InvalidInput = "invalid_input";

  public string Code { get; } = code;
}
