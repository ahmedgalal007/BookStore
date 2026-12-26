using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.UseCases;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.PurchaseOrders;
using BookStore.Web.Extensions;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class PurchaseOrdersOnPostgres(PostgresFixture fixture)
  : PurchaseOrders(fixture), IClassFixture<PostgresFixture>;

public class PurchaseOrdersOnSqlServer(SqlServerFixture fixture)
  : PurchaseOrders(fixture), IClassFixture<SqlServerFixture>;

public class PurchaseOrdersOnSqlite(SqliteFixture fixture) : PurchaseOrders(fixture), IClassFixture<SqliteFixture>;

/// <summary>Orders to publishers, from the low stock to the delivery.</summary>
public abstract class PurchaseOrders(DatabaseFixture fixture) : IAsyncLifetime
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
  public async Task ALowBookIsOrderedAndArrivesInTwoDeliveries()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 4);
    await PutAsync($"/Books/{bookId}/LowStockLevel", new { level = 10 });
    await PutAsync($"/Publishers/{publisherId}/Stock", Items((bookId, 100)));
    var item = await GetItemAsync(publisherId, bookId);
    (item.OnOrder, item.SuggestedOrder).ShouldBe((0, 16));

    var id = await CreateAsync("/PurchaseOrders", new { publisherId, items = Lines((bookId, 16)), notes = "عاجل" });
    (await GetItemAsync(publisherId, bookId)).OnOrder.ShouldBe(0); // Only a draft.
    await SendAsync($"/PurchaseOrders/{id}/Send", new { expectedOn = "2030-01-15" });
    item = await GetItemAsync(publisherId, bookId);
    (item.OnOrder, item.IsLow, item.SuggestedOrder).ShouldBe((16, true, 0));

    await SendAsync($"/PurchaseOrders/{id}/Deliveries", Items((bookId, 6)));
    item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.OnOrder, item.AtPublisher).ShouldBe((10, 10, 94));
    var order = await GetAsync<PurchaseOrderDto>($"/PurchaseOrders/{id}");
    (order.Status, order.ExpectedOn, order.IsLate, order.Notes, order.CompanyName)
      .ShouldBe(("PartiallyReceived", new DateOnly(2030, 1, 15), false, "عاجل", null));
    order.Lines.ShouldBe([new(bookId, "كتاب تجريبي", null, 16, 6)]);

    (await PostForErrorAsync($"/PurchaseOrders/{id}/Deliveries", Items((bookId, 11))))
      .ShouldBe((HttpStatusCode.BadRequest, "purchase_order.too_many_copies"));
    (await GetItemAsync(publisherId, bookId)).Available.ShouldBe(10);
    await SendAsync($"/PurchaseOrders/{id}/Deliveries", Items((bookId, 10)));
    item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.OnOrder, item.IsLow).ShouldBe((20, 0, false));
    (await PostForErrorAsync($"/PurchaseOrders/{id}/Cancel"))
      .ShouldBe((HttpStatusCode.BadRequest, "purchase_order.wrong_status"));

    var number = DocumentNumber.ForPurchaseOrder(id);
    var movements = (await GetAsync<BookStore.UseCases.PagedResult<StockMovementDto>>(
      $"/Inventory/Movements?bookId={bookId}&place=Warehouse&reason=ReceivedFromPublisher")).Items;
    movements.Select(m => (m.Change, m.PurchaseOrderId, m.PurchaseOrderNumber, m.Note))
      .ShouldBe([(10, id, number, "إذن 7"), (6, id, number, "إذن 7")]);

    var log = (await GetAsync<BookStore.UseCases.PagedResult<ActivityDto>>($"/Activity?search={number}")).Items;
    log.ShouldAllBe(e => e.Subject == "PurchaseOrder" && e.SubjectId == id);
    log.Select(e => (e.Action, string.Join(" ", e.Details.Select(d => d.To)))).ShouldBe([
      ("purchase_order.received", "10 إذن 7"), ("purchase_order.received", "6 إذن 7"),
      ("purchase_order.sent", "2030-01-15"), ("purchase_order.created", "16")]);
  }

  [Fact]
  public async Task ADraftCanBeChangedUntilItIsSent()
  {
    var publisherId = await CreatePublisherAsync();
    var firstId = await CreateBookAsync(publisherId, 0);
    var secondId = await CreateBookAsync(publisherId, 0);
    var thirdId = await CreateBookAsync(publisherId, 0);
    var id = await CreateAsync("/PurchaseOrders", new { publisherId, items = Lines((firstId, 1), (secondId, 2)) });

    await PutAsync($"/PurchaseOrders/{id}", new { items = Lines((secondId, 5), (thirdId, 3)), notes = "ملاحظة" });

    var order = await GetAsync<PurchaseOrderDto>($"/PurchaseOrders/{id}");
    (order.Status, order.Notes).ShouldBe(("Draft", "ملاحظة"));
    order.Lines.Select(line => (line.BookId, line.Quantity)).ShouldBe([(secondId, 5), (thirdId, 3)]);

    await SendAsync($"/PurchaseOrders/{id}/Send", new { });
    var response = await _client.PutAsJsonAsync($"/PurchaseOrders/{id}", new { items = Lines((firstId, 1)) }, _ct);
    (await ReadErrorAsync(response)).ShouldBe((HttpStatusCode.BadRequest, "purchase_order.wrong_status"));
  }

  [Fact]
  public async Task AnOrderHasBooksOfOnePublisher()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 0);
    var otherId = await CreateBookAsync(await CreatePublisherAsync(), 0);

    foreach (var (items, code) in new[]
    {
      (Lines((bookId, 1), (otherId, 1)), "stock.book_of_other_publisher"),
      (Lines((bookId, 1), (bookId, 1)), "stock.duplicate_book"),
      (Lines((bookId, 1), (999_999, 1)), "book.not_found")
    })
    {
      (await PostForErrorAsync("/PurchaseOrders", new { publisherId, items })).ShouldBe((HttpStatusCode.BadRequest, code));
    }

    foreach (var items in new[] { Lines(), Lines((bookId, 0)) })
    {
      (await _client.PostAsJsonAsync("/PurchaseOrders", new { publisherId, items }, _ct)).StatusCode
        .ShouldBe(HttpStatusCode.BadRequest);
    }

    (await ListAsync($"publisherId={publisherId}")).ShouldBeEmpty();
    (await _client.GetAsync("/PurchaseOrders/999999", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  [Fact]
  public async Task OrdersAreOpenUntilNothingMoreArrives()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 0);
    var draftId = await CreateAsync("/PurchaseOrders", new { publisherId, items = Lines((bookId, 10)) });
    var lateId = await CreateAsync("/PurchaseOrders", new { publisherId, items = Lines((bookId, 10)) });
    var closedId = await CreateAsync("/PurchaseOrders", new { publisherId, items = Lines((bookId, 10)) });
    await SendAsync($"/PurchaseOrders/{lateId}/Send", new { expectedOn = "2026-01-01" });
    await SendAsync($"/PurchaseOrders/{closedId}/Send", new { expectedOn = "2026-01-01" });
    await SendAsync($"/PurchaseOrders/{closedId}/Deliveries", Items((bookId, 3)));
    (await GetItemAsync(publisherId, bookId)).OnOrder.ShouldBe(17);

    await SendAsync($"/PurchaseOrders/{closedId}/Cancel");

    var item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.OnOrder).ShouldBe((3, 10));
    (await ListAsync($"publisherId={publisherId}"))
      .Select(o => (o.Id, o.Status, o.IsLate, o.Titles, o.Copies, o.ReceivedCopies)).ShouldBe([
        (closedId, "Closed", false, 1, 10, 3), (lateId, "Sent", true, 1, 10, 0), (draftId, "Draft", false, 1, 10, 0)]);
    (await ListAsync($"publisherId={publisherId}&only_open=true")).Select(o => o.Id).ShouldBe([lateId, draftId]);
    (await ListAsync($"publisherId={publisherId}&status=Closed")).Select(o => o.Id).ShouldBe([closedId]);
  }

  private static object[] Lines(params (int BookId, int Quantity)[] items) =>
    items.Select(i => (object)new { bookId = i.BookId, quantity = i.Quantity }).ToArray();

  private static object Items(params (int BookId, int Quantity)[] items) => new { items = Lines(items), note = "إذن 7" };

  private Task<int> CreatePublisherAsync() => CreateAsync("/Publishers", new { name = "دار النشر" });

  private Task<int> CreateBookAsync(int publisherId, int stockQuantity) =>
    CreateAsync("/Books", new { title = "كتاب تجريبي", publisherId, price = 100, stockQuantity });

  private async Task<InventoryItemDto> GetItemAsync(int publisherId, int bookId) =>
    (await GetAsync<BookStore.UseCases.PagedResult<InventoryItemDto>>($"/Inventory?publisherId={publisherId}")).Items
      .Single(item => item.BookId == bookId);

  private async Task<IReadOnlyList<PurchaseOrderSummaryDto>> ListAsync(string filter) =>
    (await GetAsync<BookStore.UseCases.PagedResult<PurchaseOrderSummaryDto>>($"/PurchaseOrders?per_page=100&{filter}")).Items;

  private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<T>(url, _ct))!;

  private async Task PutAsync(string url, object body)
  {
    var response = await _client.PutAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

  private Task<HttpResponseMessage> PostAsync(string url, object? body) =>
    body is null ? _client.PostAsync(url, null, _ct) : _client.PostAsJsonAsync(url, body, _ct);

  private async Task<int> CreateAsync(string url, object body)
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

  private async Task<(HttpStatusCode Status, string? Code)> PostForErrorAsync(string url, object? body = null) =>
    await ReadErrorAsync(await PostAsync(url, body));

  private async Task<(HttpStatusCode Status, string? Code)> ReadErrorAsync(HttpResponseMessage response)
  {
    var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
    return (response.StatusCode, problem.GetProperty("code").GetString());
  }
}
