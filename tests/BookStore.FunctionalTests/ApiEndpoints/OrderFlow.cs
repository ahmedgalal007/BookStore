using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.UseCases.Books;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Sales;
using BookStore.UseCases.Shipments;
using BookStore.Web.Extensions;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class OrderFlowOnPostgres(PostgresFixture fixture) : OrderFlow(fixture), IClassFixture<PostgresFixture>;

public class OrderFlowOnSqlServer(SqlServerFixture fixture) : OrderFlow(fixture), IClassFixture<SqlServerFixture>;

public class OrderFlowOnSqlite(SqliteFixture fixture) : OrderFlow(fixture), IClassFixture<SqliteFixture>;

/// <summary>Takes orders from creation to payment and delivery through the API.</summary>
public abstract class OrderFlow(DatabaseFixture fixture) : IAsyncLifetime
{
  private HttpClient _client = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync() => _client = await fixture.Factory.CreateAdministratorClientAsync(_ct);

  public ValueTask DisposeAsync()
  {
    _client?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task AnOrderIsConfirmedShippedInPartsDeliveredAndPaid()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    var seriesId = await CreateAsync("/Series", new { publisherId, name = "سلسلة" });
    var firstId = await CreateBookAsync(publisherId, 100, 10, seriesId);
    var secondId = await CreateBookAsync(publisherId, 50.50m, 5);
    var orderId = await CreateOrderAsync([(firstId, 3), (secondId, 2)], shippingFee: 40);

    // 25% off 300 and 101, plus shipping.
    var order = await GetAsync<OrderDto>($"/Orders/{orderId}");
    order.Status.ShouldBe("Pending");
    order.Currency.ShouldBe("EGP");
    order.CreatedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
    order.Total.ShouldBe(225 + 75.75m + 40);
    (await GetBookAsync(firstId)).StockQuantity.ShouldBe(10);

    var invoiceId = await CreateAsync($"/Orders/{orderId}/Confirm");
    var book = await GetBookAsync(firstId);
    book.StockQuantity.ShouldBe(7);
    book.SeriesName.ShouldBe("سلسلة");

    var partId = await CreateAsync($"/Orders/{orderId}/Shipments",
      new { items = new[] { new { bookId = firstId, quantity = 1 } } });
    await SendAsync($"/Shipments/{partId}/Ship", new { carrier = "البريد المصري", trackingNumber = "EG1" });
    await SendAsync($"/Shipments/{partId}/Deliver");
    (await GetAsync<OrderDto>($"/Orders/{orderId}")).Status.ShouldBe("PartiallyShipped");

    var restId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });
    await SendAsync($"/Shipments/{restId}/Ship", new { carrier = "البريد المصري" });
    await SendAsync($"/Shipments/{restId}/Deliver");

    order = await GetAsync<OrderDto>($"/Orders/{orderId}");
    order.Status.ShouldBe("Delivered");
    order.InvoiceId.ShouldBe(invoiceId);
    order.Shipments.Count.ShouldBe(2);
    order.Shipments[1].Lines.Select(l => l.Quantity).ShouldBe([2, 2], ignoreOrder: true);

    await SendAsync($"/Invoices/{invoiceId}/Payments", new { amount = 300, method = "Cash" });
    (await PostForErrorAsync($"/Invoices/{invoiceId}/Payments", new { amount = 100, method = "Cash" }))
      .ShouldBe((HttpStatusCode.BadRequest, "invoice.overpaid"));
    await SendAsync($"/Invoices/{invoiceId}/Payments", new { amount = 40.75, method = "BankTransfer", reference = "T1" });

    var invoice = await GetAsync<InvoiceDto>($"/Invoices/{invoiceId}");
    invoice.Status.ShouldBe("Paid");
    invoice.Balance.ShouldBe(0);
    invoice.Payments.Select(p => p.Amount).ShouldBe([300, 40.75m]);

    (await GetAsync<BookStore.UseCases.PagedResult<OrderSummaryDto>>("/Orders?status=Delivered")).Items
      .Single(o => o.Id == orderId).Total.ShouldBe(340.75m);
    (await GetAsync<BookStore.UseCases.PagedResult<InvoiceSummaryDto>>("/Invoices?status=Paid")).Items
      .ShouldContain(i => i.Id == invoiceId);
    (await GetAsync<BookStore.UseCases.PagedResult<ShipmentDto>>("/Shipments?status=Delivered")).Items
      .Count(s => s.OrderId == orderId).ShouldBe(2);
  }

  [Fact]
  public async Task CancellingAConfirmedOrderReturnsTheStockAndVoidsTheInvoice()
  {
    var bookId = await CreateBookAsync(await CreatePublisherAsync(), 100, 5);
    var orderId = await CreateOrderAsync([(bookId, 5)]);
    var invoiceId = await CreateAsync($"/Orders/{orderId}/Confirm");
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });

    (await PostForErrorAsync($"/Orders/{orderId}/Cancel")).ShouldBe((HttpStatusCode.BadRequest, "order.has_shipments"));

    await SendAsync($"/Shipments/{shipmentId}/Cancel");
    await SendAsync($"/Orders/{orderId}/Cancel");

    (await GetBookAsync(bookId)).StockQuantity.ShouldBe(5);
    (await GetAsync<InvoiceDto>($"/Invoices/{invoiceId}")).Status.ShouldBe("Void");
    (await GetAsync<OrderDto>($"/Orders/{orderId}")).Status.ShouldBe("Cancelled");
  }

  [Fact]
  public async Task AnOrderWithoutEnoughStockChangesNothing()
  {
    var publisherId = await CreatePublisherAsync();
    var plentyId = await CreateBookAsync(publisherId, 100, 50);
    var scarceId = await CreateBookAsync(publisherId, 100, 1);
    var orderId = await CreateOrderAsync([(plentyId, 2), (scarceId, 2)]);

    (await PostForErrorAsync($"/Orders/{orderId}/Confirm"))
      .ShouldBe((HttpStatusCode.BadRequest, "book.insufficient_stock"));

    (await GetBookAsync(plentyId)).StockQuantity.ShouldBe(50);
    (await GetAsync<OrderDto>($"/Orders/{orderId}")).Status.ShouldBe("Pending");
  }

  [Fact]
  public async Task OrdersConfirmedTogetherNeverOversellABook()
  {
    var bookId = await CreateBookAsync(await CreatePublisherAsync(), 100, 3);
    var orderIds = new List<int>();
    for (var i = 0; i < 6; i++) orderIds.Add(await CreateOrderAsync([(bookId, 1)]));

    var responses = await Task.WhenAll(
      orderIds.Select(id => _client.PostAsync($"/Orders/{id}/Confirm", null, _ct)));

    var confirmed = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
    confirmed.ShouldBeInRange(1, 3);
    responses.Where(r => r.StatusCode != HttpStatusCode.Created)
      .ShouldAllBe(r => r.StatusCode == HttpStatusCode.Conflict || r.StatusCode == HttpStatusCode.BadRequest);
    (await GetBookAsync(bookId)).StockQuantity.ShouldBe(3 - confirmed);
  }

  [Fact]
  public async Task AForeignCurrencyOrderKeepsItsExchangeRateAndIsReportedInEgp()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 100, 5);
    (await PostForErrorAsync("/Orders", await OrderRequestAsync([(bookId, 1)], currency: "GBP")))
      .ShouldBe((HttpStatusCode.BadRequest, "currency.no_rate"));

    await SetRateAsync("USD", 50);
    var orderId = await CreateOrderAsync([(bookId, 2)], currency: "USD");
    await SetRateAsync("USD", 60);
    var invoiceId = await CreateAsync($"/Orders/{orderId}/Confirm");
    await SendAsync($"/Invoices/{invoiceId}/Payments", new { amount = 1, method = "Card" });

    var order = await GetAsync<OrderDto>($"/Orders/{orderId}");
    order.ExchangeRate.ShouldBe(50);
    order.Lines.Single().UnitPrice.ShouldBe(2);
    order.Total.ShouldBe(3);

    var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd");
    var to = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd");
    var report = await GetAsync<SalesReportDto>($"/Sales/Report?from={from}&to={to}");
    report.ByPublisher.Single(p => p.Id == publisherId).Amount.ShouldBe(150);
    report.TopBooks.ShouldContain(b => b.Id == bookId && b.Copies == 2 && b.Amount == 150);
    report.Invoiced.ShouldBeGreaterThanOrEqualTo(150);
    report.Collected.ShouldBeGreaterThanOrEqualTo(50);
    report.Outstanding.ShouldBeGreaterThanOrEqualTo(100);

    var empty = await GetAsync<SalesReportDto>("/Sales/Report?from=2001-01-01&to=2001-01-31");
    empty.Invoiced.ShouldBe(0);
    empty.ByPublisher.ShouldBeEmpty();
  }

  [Fact]
  public async Task BooksAreFoundByPartOfTheirTitle()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 100, 0);

    var result = await GetAsync<BookStore.UseCases.PagedResult<BookDto>>(
      $"/Books?search={Uri.EscapeDataString("تجريبي")}&publisherId={publisherId}&only_active=true");

    result.Items.Single().Id.ShouldBe(bookId);
  }

  [Fact]
  public async Task WrongInputIsRejected()
  {
    (await _client.GetAsync("/Orders/999999", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    (await _client.GetAsync("/Orders?status=Lost", _ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await _client.PostAsJsonAsync("/Orders", new { customerId = 0 }, _ct)).StatusCode
      .ShouldBe(HttpStatusCode.BadRequest);
  }

  private Task<int> CreatePublisherAsync() => CreateAsync("/Publishers", new { name = "دار النشر" });

  private Task<int> CreateBookAsync(int publisherId, decimal price, int stockQuantity, int? seriesId = null) =>
    CreateAsync("/Books", new { title = "كتاب تجريبي", publisherId, price, stockQuantity, seriesId });

  private async Task<object> OrderRequestAsync((int BookId, int Quantity)[] items, decimal shippingFee = 0,
    string currency = "EGP")
  {
    var customerId = await CreateAsync("/Customers",
      new { name = "مكتبة", type = "Bookstore", address = "القاهرة", discountPercent = 25 });
    return new
    {
      customerId,
      currency,
      shippingFee,
      items = items.Select(i => new { bookId = i.BookId, quantity = i.Quantity })
    };
  }

  private async Task<int> CreateOrderAsync((int BookId, int Quantity)[] items, decimal shippingFee = 0,
    string currency = "EGP") =>
    await CreateAsync("/Orders", await OrderRequestAsync(items, shippingFee, currency));

  private Task<BookDto> GetBookAsync(int id) => GetAsync<BookDto>($"/Books/{id}");

  private async Task SetRateAsync(string currency, decimal rateToBase) =>
    (await _client.PutAsJsonAsync($"/ExchangeRates/{currency}", new { rateToBase }, _ct)).EnsureSuccessStatusCode();

  private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<T>(url, _ct))!;

  private Task<HttpResponseMessage> PostAsync(string url, object? body) =>
    body is null ? _client.PostAsync(url, null, _ct) : _client.PostAsJsonAsync(url, body, _ct);

  private async Task<int> CreateAsync(string url, object? body = null)
  {
    var response = await PostAsync(url, body);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task SendAsync(string url, object? body = null)
  {
    var response = await PostAsync(url, body);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

  private async Task<(HttpStatusCode Status, string? Code)> PostForErrorAsync(string url, object? body = null)
  {
    var response = await PostAsync(url, body);
    var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
    return (response.StatusCode, problem.GetProperty("code").GetString());
  }
}
