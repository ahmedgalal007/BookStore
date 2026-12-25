using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.UseCases;
using BookStore.UseCases.Payouts;
using BookStore.Web.Extensions;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class PublisherPayoutsOnPostgres(PostgresFixture fixture)
  : PublisherPayouts(fixture), IClassFixture<PostgresFixture>;

public class PublisherPayoutsOnSqlServer(SqlServerFixture fixture)
  : PublisherPayouts(fixture), IClassFixture<SqlServerFixture>;

public class PublisherPayoutsOnSqlite(SqliteFixture fixture) : PublisherPayouts(fixture), IClassFixture<SqliteFixture>;

/// <summary>What publishers earn from sales, and what they were paid.</summary>
public abstract class PublisherPayouts(DatabaseFixture fixture) : IAsyncLifetime
{
  private static DateOnly Today => BusinessCalendar.DayOf(DateTime.UtcNow);

  private HttpClient _client = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync() => _client = await fixture.Factory.CreateAdministratorClientAsync(_ct);

  public ValueTask DisposeAsync()
  {
    _client?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task EachPublisherIsOwedItsShareOfAnOrderUntilItIsPaid()
  {
    var name = $"ناشر {Guid.NewGuid():N}";
    var first = await CreateAsync("/Publishers", new { name = name + " 1" });
    var second = await CreateAsync("/Publishers", new { name = name + " 2" });
    await SetTermsAsync(second, 50, "CoverPrice", 0);
    var firstBook = await CreateBookAsync(first, 100);
    await ConfirmOrderAsync((firstBook, 2), (await CreateBookAsync(second, 80), 1));

    // 60% of 200 less 25%, due in 30 days; 50% of 80 before the discount, due today.
    var balances = await GetAsync<BookStore.UseCases.PagedResult<PublisherBalanceDto>>(
      $"/Publishers/Balances?search={Uri.EscapeDataString(name)}");
    balances.Items.Select(b => (b.PublisherId, b.Balance, b.Due)).ShouldBe([(second, 40, 40), (first, 90, 0)]);

    // New terms leave earlier sales alone.
    await SetTermsAsync(first, 10, "SalePrice", 5);
    (await PostForErrorAsync($"/Publishers/{first}/Payouts", PayoutOf(90.01m)))
      .ShouldBe((HttpStatusCode.BadRequest, "payout.more_than_owed"));
    (await PostForErrorAsync($"/Publishers/{first}/Payouts", PayoutOf(1, Today.AddDays(1))))
      .ShouldBe((HttpStatusCode.BadRequest, "payout.future_date"));
    var mistake = await CreateAsync($"/Publishers/{first}/Payouts", PayoutOf(90));
    await SendAsync($"/Payouts/{mistake}/Cancel");
    await CreateAsync($"/Publishers/{first}/Payouts", PayoutOf(30.50m));

    var statement = await GetStatementAsync(first, Today, Today);
    statement.Terms.ShouldBe(new PayoutTermsDto(10, "SalePrice", 5));
    statement.Publisher.Balance.ShouldBe(59.50m);
    (statement.OpeningBalance, statement.Sold, statement.Returned, statement.Paid, statement.ClosingBalance)
      .ShouldBe((0, 90, 0, 30.50m, 59.50m));
    statement.Books.ShouldBe([new StatementBookDto(firstBook, "كتاب تجريبي", 2, 0, 90)]);
    statement.Payouts.Select(p => (p.Amount, p.IsCancelled)).ShouldBe([(30.50m, false), (90, true)]);

    var later = await GetStatementAsync(first, Today.AddDays(1), Today.AddDays(2));
    (later.OpeningBalance, later.Sold, later.Paid, later.ClosingBalance).ShouldBe((59.50m, 0, 0, 59.50m));
  }

  [Fact]
  public async Task ACancelledOrderIsNotOwed()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var orderId = await ConfirmOrderAsync((await CreateBookAsync(publisherId, 100), 1));
    (await GetStatementAsync(publisherId, Today, Today)).Publisher.Balance.ShouldBe(45);

    await SendAsync($"/Orders/{orderId}/Cancel");

    var statement = await GetStatementAsync(publisherId, Today, Today);
    statement.Publisher.Balance.ShouldBe(0);
    statement.Books.ShouldBeEmpty();
  }

  [Fact]
  public async Task ReturnedCopiesReduceWhatIsOwedEvenAfterThePayout()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    await SetTermsAsync(publisherId, 60, "SalePrice", 0);
    var bookId = await CreateBookAsync(publisherId, 100);
    var orderId = await ConfirmOrderAsync((bookId, 3));
    await CreateAsync($"/Publishers/{publisherId}/Payouts", PayoutOf(135));

    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });
    await SendAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري" });
    await SendAsync($"/Shipments/{shipmentId}/Deliver");
    var returnId = await CreateAsync($"/Orders/{orderId}/Returns",
      new { reason = "Damaged", items = new[] { new { bookId, quantity = 2 } } });
    (await GetStatementAsync(publisherId, Today, Today)).Returned.ShouldBe(0);

    // One of the two copies comes back, too damaged to sell again.
    await SendAsync($"/Returns/{returnId}/Receive", new { items = new[] { new { bookId, restocked = 0, damaged = 1 } } });

    var statement = await GetStatementAsync(publisherId, Today, Today);
    (statement.Sold, statement.Returned, statement.ClosingBalance).ShouldBe((135, 45, -45));
    (statement.Publisher.Balance, statement.Publisher.Due).ShouldBe((-45, 0));
    statement.Books.Single().ShouldBe(new StatementBookDto(bookId, "كتاب تجريبي", 3, 1, 90));
  }

  [Fact]
  public async Task PayoutsRecordedTogetherNeverExceedWhatIsOwed()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    await ConfirmOrderAsync((await CreateBookAsync(publisherId, 100), 2));

    var responses = await Task.WhenAll(Enumerable.Range(0, 5)
      .Select(_ => _client.PostAsJsonAsync($"/Publishers/{publisherId}/Payouts", PayoutOf(60), _ct)));

    responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
    responses.Where(r => r.StatusCode != HttpStatusCode.Created)
      .ShouldAllBe(r => r.StatusCode == HttpStatusCode.Conflict || r.StatusCode == HttpStatusCode.BadRequest);
    (await GetStatementAsync(publisherId, Today, Today)).Publisher.Balance.ShouldBe(30);
  }

  [Fact]
  public async Task WrongTermsAreRejected()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });

    foreach (var terms in new object[] { new { }, new { sharePercent = 101, shareBasis = "SalePrice", paymentDays = 1 },
      new { sharePercent = 10, shareBasis = "Guess", paymentDays = 1 } })
    {
      (await _client.PutAsJsonAsync($"/Publishers/{publisherId}/PayoutTerms", terms, _ct)).StatusCode
        .ShouldBe(HttpStatusCode.BadRequest);
    }

    (await _client.GetAsync($"/Publishers/999999/Statement?from={Today:O}&to={Today:O}", _ct)).StatusCode
      .ShouldBe(HttpStatusCode.NotFound);
  }

  private static object PayoutOf(decimal amount, DateOnly? paidOn = null) =>
    new { amount, method = "BankTransfer", reference = "T1", paidOn = paidOn ?? Today };

  private async Task SetTermsAsync(int publisherId, decimal sharePercent, string shareBasis, int paymentDays) =>
    (await _client.PutAsJsonAsync($"/Publishers/{publisherId}/PayoutTerms",
      new { sharePercent, shareBasis, paymentDays }, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

  private Task<int> CreateBookAsync(int publisherId, decimal price) =>
    CreateAsync("/Books", new { title = "كتاب تجريبي", publisherId, price, stockQuantity = 10 });

  /// <summary>Confirms an order from a customer with a discount of 25%.</summary>
  private async Task<int> ConfirmOrderAsync(params (int BookId, int Quantity)[] items)
  {
    var customerId = await CreateAsync("/Customers",
      new { name = "مكتبة", type = "Bookstore", address = "القاهرة", discountPercent = 25 });
    var orderId = await CreateAsync("/Orders",
      new { customerId, currency = "EGP", items = items.Select(i => new { bookId = i.BookId, quantity = i.Quantity }) });
    await CreateAsync($"/Orders/{orderId}/Confirm");
    return orderId;
  }

  private Task<PublisherStatementDto> GetStatementAsync(int publisherId, DateOnly from, DateOnly to) =>
    GetAsync<PublisherStatementDto>($"/Publishers/{publisherId}/Statement?from={from:O}&to={to:O}");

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

  private async Task<(HttpStatusCode Status, string? Code)> PostForErrorAsync(string url, object body)
  {
    var response = await PostAsync(url, body);
    var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
    return (response.StatusCode, problem.GetProperty("code").GetString());
  }
}
