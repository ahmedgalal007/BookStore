using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Shop;
using BookStore.UseCases.Shop.Accounts;
using BookStore.Web.Extensions;
using BookStore.Web.Shop.Accounts;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class ShopFlowOnPostgres(PostgresFixture fixture) : ShopFlow(fixture), IClassFixture<PostgresFixture>;

public class ShopFlowOnSqlServer(SqlServerFixture fixture) : ShopFlow(fixture), IClassFixture<SqlServerFixture>;

public class ShopFlowOnSqlite(SqliteFixture fixture) : ShopFlow(fixture), IClassFixture<SqliteFixture>;

/// <summary>What visitors and customers of the storefront do through the API. An order's shipping fee is 50 EGP here.</summary>
public abstract class ShopFlow(DatabaseFixture fixture) : IAsyncLifetime
{
  private const string Password = "my-password";

  private HttpClient _admin = null!;
  private HttpClient _visitor = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync()
  {
    _admin = await fixture.Factory.CreateAdministratorClientAsync(_ct);
    _visitor = fixture.Factory.CreateClient();
  }

  public ValueTask DisposeAsync()
  {
    _admin?.Dispose();
    _visitor?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task ACustomerOrdersAndFollowsTheOrderUntilItIsPaidAndReturned()
  {
    var bookId = await CreateBookAsync(100, stock: 5);
    var (customer, email) = await RegisterAsync();

    var quote = await QuoteAsync(customer, (bookId, 2));
    quote.Total.ShouldBe(250);
    var orderId = await PlaceAsync(customer, OrderRequest(250, (bookId, 2)));

    var placed = await GetAsync<OrderDto>(_admin, $"/Orders/{orderId}");
    placed.Status.ShouldBe("Pending");
    placed.CustomerName.ShouldBe("قارئة");
    placed.CustomerPhone.ShouldBe("01000000009");
    placed.ShippingAddress.ShouldBe("شارع النيل، القاهرة");
    placed.Notes.ShouldBe("بعد الظهر");
    (await GetAsync<ShopOrderDto>(customer, $"/Shop/Orders/{orderId}")).Balance.ShouldBeNull();

    var account = await GetAsync<CustomerAccountDto>(customer, "/Shop/Account");
    account.Email.ShouldBe(email);
    account.Address.ShouldBe("شارع النيل، القاهرة");

    var invoiceId = await CreateAsync($"/Orders/{orderId}/Confirm");
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });
    (await _admin.PostAsJsonAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري", trackingNumber = "EG7" },
      _ct)).EnsureSuccessStatusCode();
    (await _admin.PostAsJsonAsync($"/Invoices/{invoiceId}/Payments", new { amount = 200, method = "Cash" }, _ct))
      .EnsureSuccessStatusCode();

    var order = await GetAsync<ShopOrderDto>(customer, $"/Shop/Orders/{orderId}");
    order.Status.ShouldBe("Shipped");
    order.PaidAmount.ShouldBe(200);
    order.Balance.ShouldBe(50);
    order.Shipments.Single().TrackingNumber.ShouldBe("EG7");
    order.Shipments.Single().Lines.Single().Quantity.ShouldBe(2);
    (await GetAsync<BookStore.UseCases.PagedResult<ShopOrderSummaryDto>>(customer, "/Shop/Orders")).Items.Single().Total.ShouldBe(250);
    (await ErrorAsync(await customer.PostAsync($"/Shop/Orders/{orderId}/Cancel", null, _ct))).ShouldBe("order.wrong_status");

    // Both books come back after 200 was paid. Only the shipping of 50 is still owed.
    (await _admin.PostAsync($"/Shipments/{shipmentId}/Deliver", null, _ct)).EnsureSuccessStatusCode();
    var returnId = await CreateAsync($"/Orders/{orderId}/Returns",
      new { reason = "ChangedMind", items = new[] { new { bookId, quantity = 2 } } });
    (await _admin.PostAsJsonAsync($"/Returns/{returnId}/Receive",
      new { items = new[] { new { bookId, restocked = 2, damaged = 0 } } }, _ct)).EnsureSuccessStatusCode();
    order = await GetAsync<ShopOrderDto>(customer, $"/Shop/Orders/{orderId}");
    order.CreditedAmount.ShouldBe(200);
    order.RefundDue.ShouldBe(150);
    order.Balance.ShouldBe(0);
  }

  [Fact]
  public async Task SendingACheckoutTwiceMakesOneOrder()
  {
    var bookId = await CreateBookAsync(100, stock: 50);
    var (customer, _) = await RegisterAsync();
    var request = OrderRequest(150, (bookId, 1));

    var together = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => PlaceAsync(customer, request)));
    var later = await PlaceAsync(customer, request);

    together.Append(later).Distinct().Count().ShouldBe(1);
    (await GetAsync<BookStore.UseCases.PagedResult<ShopOrderSummaryDto>>(customer, "/Shop/Orders")).TotalCount.ShouldBe(1);
  }

  [Fact]
  public async Task AnOrderNeedsTheTotalThatTheCustomerSaw()
  {
    var bookId = await CreateBookAsync(100, stock: 5);
    var (customer, _) = await RegisterAsync();

    (await ErrorAsync(await customer.PostAsJsonAsync("/Shop/Orders", OrderRequest(149, (bookId, 1)), _ct)))
      .ShouldBe("order.price_changed");
    (await GetAsync<BookStore.UseCases.PagedResult<ShopOrderSummaryDto>>(customer, "/Shop/Orders")).TotalCount.ShouldBe(0);
  }

  [Fact]
  public async Task AQuoteSaysWhichBooksCannotBeOrdered()
  {
    var scarce = await CreateBookAsync(100, stock: 1);
    var unsold = await CreateBookAsync(100, stock: 5, isActive: false);
    var priced = await CreateBookAsync(100, stock: 5, currency: "LYD");

    var quote = await QuoteAsync(_visitor, (scarce, 2), (unsold, 1), (priced, 1), (999999, 1));

    quote.Lines.Select(line => line.Problem)
      .ShouldBe(["book.insufficient_stock", "order.book_not_sold", "currency.no_rate", "book.not_found"]);
    quote.Lines[0].AvailableQuantity.ShouldBe(1);
    quote.Subtotal.ShouldBe(200);

    var (customer, _) = await RegisterAsync();
    (await ErrorAsync(await customer.PostAsJsonAsync("/Shop/Orders", OrderRequest(250, (scarce, 2)), _ct)))
      .ShouldBe("book.insufficient_stock");
    (await _visitor.GetAsync($"/Shop/Books/{unsold}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    (await GetAsync<ShopBookDto>(_visitor, $"/Shop/Books/{priced}")).Price.ShouldBeNull();
  }

  [Fact]
  public async Task ADiscountFromStaffLowersTheCustomersPrices()
  {
    var bookId = await CreateBookAsync(100, stock: 5);
    var (customer, email) = await RegisterAsync();
    var name = $"مكتبة {email}";
    (await customer.PutAsJsonAsync("/Shop/Account", new { name, phone = "1", address = "الجيزة" }, _ct))
      .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    var record = (await GetAsync<BookStore.UseCases.PagedResult<CustomerDto>>(_admin,
      $"/Customers?search={Uri.EscapeDataString(name)}")).Items.Single();
    record.Type.ShouldBe("Bookstore");
    record.DiscountPercent.ShouldBe(0);
    (await _admin.PutAsJsonAsync($"/Customers/{record.Id}", record with { DiscountPercent = 25 }, _ct))
      .EnsureSuccessStatusCode();

    (await QuoteAsync(customer, (bookId, 2))).Subtotal.ShouldBe(150);
    (await QuoteAsync(_visitor, (bookId, 2))).Subtotal.ShouldBe(200);
    var orderId = await PlaceAsync(customer, OrderRequest(200, (bookId, 2)));
    (await GetAsync<OrderDto>(_admin, $"/Orders/{orderId}")).Total.ShouldBe(200);
  }

  [Fact]
  public async Task VatIsInTheQuoteAndTheOrderAlike()
  {
    var bookId = await CreateBookAsync(100, stock: 5);
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    var pensId = await CreateAsync("/Books",
      new { title = "أقلام", publisherId, price = 33.33, stockQuantity = 5, isVatable = true });
    var (customer, _) = await RegisterAsync();
    await SetVatAsync(true);
    try
    {
      // 14% of 99.99 and of the shipping. Books are exempt.
      var quote = await QuoteAsync(customer, (bookId, 1), (pensId, 3));
      quote.Vat.ShouldBe(14.00m + 7);
      quote.Total.ShouldBe(199.99m + 50 + 21);
      (await QuoteAsync(_visitor, (bookId, 1), (pensId, 3))).Total.ShouldBe(quote.Total);

      var orderId = await PlaceAsync(customer, OrderRequest(quote.Total, (bookId, 1), (pensId, 3)));
      await CreateAsync($"/Orders/{orderId}/Confirm");
      var order = await GetAsync<ShopOrderDto>(customer, $"/Shop/Orders/{orderId}");
      order.Vat.ShouldBe(quote.Vat);
      order.Total.ShouldBe(quote.Total);
      order.Balance.ShouldBe(quote.Total);
    }
    finally
    {
      await SetVatAsync(false);
    }
  }

  [Fact]
  public async Task PricesAndShippingAreConvertedToTheChosenCurrency()
  {
    (await _admin.PutAsJsonAsync("/ExchangeRates/USD", new { rateToBase = 50 }, _ct)).EnsureSuccessStatusCode();
    var bookId = await CreateBookAsync(100, stock: 5);

    (await GetAsync<List<string>>(_visitor, "/Shop/Currencies")).ShouldBe(["EGP", "USD"]);
    (await GetAsync<ShopBookDto>(_visitor, $"/Shop/Books/{bookId}?currency=USD")).Price.ShouldBe(2);
    var response = await _visitor.PostAsJsonAsync("/Shop/Quote",
      new { currency = "USD", items = new[] { new { bookId, quantity = 3 } } }, _ct);
    (await response.Content.ReadFromJsonAsync<QuoteDto>(_ct))!.Total.ShouldBe(7);
  }

  [Fact]
  public async Task OrdersAreOnlyForTheirOwnCustomer()
  {
    var bookId = await CreateBookAsync(100, stock: 5);
    var (owner, _) = await RegisterAsync();
    var (other, _) = await RegisterAsync();
    var orderId = await PlaceAsync(owner, OrderRequest(150, (bookId, 1)));

    (await other.GetAsync($"/Shop/Orders/{orderId}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    (await other.PostAsync($"/Shop/Orders/{orderId}/Cancel", null, _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

    (await owner.PostAsync($"/Shop/Orders/{orderId}/Cancel", null, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetAsync<ShopOrderDto>(owner, $"/Shop/Orders/{orderId}")).Status.ShouldBe("Cancelled");
  }

  [Fact]
  public async Task CustomersAndStaffCannotUseEachOthersEndpoints()
  {
    var (customer, email) = await RegisterAsync();

    foreach (var url in new[] { "/Orders", "/Books", "/Customers", "/Auth/Session", "/Staff" })
      (await customer.GetAsync(url, _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, url);
    (await _admin.GetAsync("/Shop/Account", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await ErrorAsync(await _visitor.PostAsJsonAsync("/Auth/SignIn", new { email, password = Password }, _ct)))
      .ShouldBe("auth.wrong_credentials");
  }

  [Fact]
  public async Task AnEmailHasOneAccountAndAPasswordAMinimumLength()
  {
    var (_, email) = await RegisterAsync();

    (await ErrorAsync(await RegisterAsync(email.ToUpperInvariant(), Password))).ShouldBe("account.email_taken");
    (await ErrorAsync(await RegisterAsync($"{Guid.NewGuid():N}@example.com", "short"))).ShouldBe("account.weak_password");

    var fresh = $"{Guid.NewGuid():N}@example.com";
    var together = await Task.WhenAll(RegisterAsync(fresh, Password), RegisterAsync(fresh, Password));
    together.Select(r => r.StatusCode).Order().ShouldBe([HttpStatusCode.OK, HttpStatusCode.BadRequest]);
  }

  [Fact]
  public async Task FiveWrongPasswordsLockTheAccountUntilThePasswordIsReset()
  {
    var (customer, email) = await RegisterAsync();
    for (var i = 0; i < 5; i++) (await SignInAsync(email, "wrong-password")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await ErrorAsync(await SignInAsync(email, Password))).ShouldBe("auth.wrong_credentials");

    // The second request comes too soon, so it sends nothing.
    for (var i = 0; i < 2; i++) await ForgotPasswordAsync(email);
    var token = Regex.Match(fixture.Factory.Emails.Single(e => e.To == email).Body, "token=([0-9A-F]+)").Groups[1].Value;

    (await ErrorAsync(await ResetPasswordAsync(token, "short"))).ShouldBe("account.weak_password");
    (await ResetPasswordAsync(token, "a-new-password")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await ErrorAsync(await ResetPasswordAsync(token, "another-password"))).ShouldBe("account.reset_expired");

    (await customer.GetAsync("/Shop/Account", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await SignInAsync(email, "a-new-password")).StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  [Fact]
  public async Task AResetLinkWorksForAnHourAndAnUnknownEmailGetsNoAnswer()
  {
    var (_, email) = await RegisterAsync();
    await ForgotPasswordAsync("nobody@example.com");
    fixture.Factory.Emails.ShouldNotContain(e => e.To == "nobody@example.com");

    await ForgotPasswordAsync(email);
    var token = Regex.Match(fixture.Factory.Emails.Single(e => e.To == email).Body, "token=([0-9A-F]+)").Groups[1].Value;
    using (var scope = fixture.Factory.Services.CreateScope())
    {
      await scope.ServiceProvider.GetRequiredService<AppDbContext>().CustomerAccounts.Where(a => a.Email == email)
        .ExecuteUpdateAsync(u => u.SetProperty(a => a.ResetTokenCreatedAtUtc, DateTime.UtcNow.AddMinutes(-61)), _ct);
    }

    (await ErrorAsync(await ResetPasswordAsync(token, "a-new-password"))).ShouldBe("account.reset_expired");
  }

  [Fact]
  public async Task ChangingThePasswordAndSigningOutEndSessions()
  {
    var (first, email) = await RegisterAsync();
    using var second = await ToClientAsync(await SignInAsync(email, Password));

    (await ErrorAsync(await ChangePasswordAsync(second, "wrong-password"))).ShouldBe("account.wrong_password");
    (await ChangePasswordAsync(second, Password)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await first.GetAsync("/Shop/Account", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await second.GetAsync("/Shop/Account", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    (await second.PostAsync("/Shop/Auth/SignOut", null, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await second.GetAsync("/Shop/Account", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task VisitorsBrowseASeriesInItsOrderWithoutSeeingTheStock()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    var seriesId = await CreateAsync("/Series", new { publisherId, name = "سلسلة" });
    foreach (var (title, number) in new[] { ("أ", 2), ("ب", 1) })
      await CreateAsync("/Books", new { title, publisherId, price = 10, stockQuantity = 0, seriesId, numberInSeries = number });

    var json = await _visitor.GetStringAsync($"/Shop/Books?seriesId={seriesId}", _ct);

    json.ShouldNotContain("stockQuantity");
    var books = JsonSerializer.Deserialize<BookStore.UseCases.PagedResult<ShopBookDto>>(json, JsonSerializerOptions.Web)!;
    books.Items.Select(b => b.Title).ShouldBe(["ب", "أ"]);
    books.Items.ShouldAllBe(b => !b.IsInStock);
  }

  private static object OrderRequest(decimal expectedTotal, params (int BookId, int Quantity)[] items) => new
  {
    checkoutId = Guid.NewGuid(),
    currency = "EGP",
    phone = "01000000009",
    shippingAddress = "شارع النيل، القاهرة",
    notes = "بعد الظهر",
    expectedTotal,
    items = items.Select(i => new { bookId = i.BookId, quantity = i.Quantity })
  };

  private async Task SetVatAsync(bool isOn) =>
    (await _admin.PutAsJsonAsync("/Tax/Profile", new { chargesVat = isOn, isShippingVatable = isOn }, _ct))
      .EnsureSuccessStatusCode();

  private async Task<int> PlaceAsync(HttpClient customer, object request)
  {
    var response = await customer.PostAsJsonAsync("/Shop/Orders", request, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task<QuoteDto> QuoteAsync(HttpClient client, params (int BookId, int Quantity)[] items)
  {
    var response = await client.PostAsJsonAsync("/Shop/Quote",
      new { currency = "EGP", items = items.Select(i => new { bookId = i.BookId, quantity = i.Quantity }) }, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<QuoteDto>(_ct))!;
  }

  private async Task<int> CreateBookAsync(decimal price, int stock, string currency = "EGP", bool isActive = true)
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    var id = await CreateAsync("/Books", new { title = "كتاب", publisherId, price, currency, stockQuantity = stock });
    if (!isActive)
    {
      (await _admin.PutAsJsonAsync($"/Books/{id}", new { title = "كتاب", publisherId, price, currency, isActive }, _ct))
        .EnsureSuccessStatusCode();
    }

    return id;
  }

  private async Task<(HttpClient Client, string Email)> RegisterAsync()
  {
    var email = $"{Guid.NewGuid():N}@example.com";
    return (await ToClientAsync(await RegisterAsync(email, Password)), email);
  }

  private Task<HttpResponseMessage> RegisterAsync(string email, string password) =>
    _visitor.PostAsJsonAsync("/Shop/Auth/Register", new { name = "قارئة", type = "Bookstore", email, password }, _ct);

  private Task<HttpResponseMessage> SignInAsync(string email, string password) =>
    _visitor.PostAsJsonAsync("/Shop/Auth/SignIn", new { email, password }, _ct);

  private async Task ForgotPasswordAsync(string email) =>
    (await _visitor.PostAsJsonAsync("/Shop/Auth/ForgotPassword", new { email }, _ct))
      .StatusCode.ShouldBe(HttpStatusCode.NoContent);

  private Task<HttpResponseMessage> ResetPasswordAsync(string token, string newPassword) =>
    _visitor.PostAsJsonAsync("/Shop/Auth/ResetPassword", new { token, newPassword }, _ct);

  private Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string currentPassword) =>
    client.PostAsJsonAsync("/Shop/Auth/ChangePassword", new { currentPassword, newPassword = "a-new-password" }, _ct);

  private async Task<HttpClient> ToClientAsync(HttpResponseMessage response)
  {
    response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(_ct));
    var client = fixture.Factory.CreateClient();
    client.DefaultRequestHeaders.Authorization =
      new("Bearer", (await response.Content.ReadFromJsonAsync<CustomerSignInResponse>(_ct))!.Token);
    return client;
  }

  private async Task<T> GetAsync<T>(HttpClient client, string url) => (await client.GetFromJsonAsync<T>(url, _ct))!;

  private async Task<int> CreateAsync(string url, object? body = null)
  {
    var response = body is null ? await _admin.PostAsync(url, null, _ct) : await _admin.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task<string?> ErrorAsync(HttpResponseMessage response)
  {
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    return (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString();
  }
}
