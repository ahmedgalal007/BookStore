using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.UseCases;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Books;
using BookStore.UseCases.Inventory;
using BookStore.Web.Extensions;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class InventoryOnPostgres(PostgresFixture fixture) : Inventory(fixture), IClassFixture<PostgresFixture>;

public class InventoryOnSqlServer(SqlServerFixture fixture) : Inventory(fixture), IClassFixture<SqlServerFixture>;

public class InventoryOnSqlite(SqliteFixture fixture) : Inventory(fixture), IClassFixture<SqliteFixture>;

/// <summary>The stock in the warehouse and at the publishers.</summary>
public abstract class Inventory(DatabaseFixture fixture) : IAsyncLifetime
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
  public async Task BooksMoveBetweenThePublisherAndTheWarehouse()
  {
    var publisherId = await CreatePublisherAsync();
    var firstId = await CreateBookAsync(publisherId, 5);
    var secondId = await CreateBookAsync(publisherId, 0);
    (await GetItemAsync(publisherId, firstId)).AtPublisher.ShouldBeNull();

    await PutAsync($"/Publishers/{publisherId}/Stock", Items((firstId, 100), (secondId, 0)));
    await SendAsync($"/Publishers/{publisherId}/Deliveries", Items((firstId, 30), (secondId, 7)));
    await SendAsync($"/Publishers/{publisherId}/BooksSentBack", Items((firstId, 4)));

    var first = await GetItemAsync(publisherId, firstId);
    (first.Available, first.OnHand, first.AtPublisher).ShouldBe((31, 31, 74));
    first.PublisherReportedAtUtc!.Value.ShouldBe(DateTime.UtcNow, TimeSpan.FromMinutes(5));
    (await GetItemAsync(publisherId, secondId)).AtPublisher.ShouldBe(0);
    (await GetAsync<BookDto>($"/Books/{firstId}")).PublisherStock.ShouldBe(74);

    (await ListMovementsAsync($"bookId={firstId}")).Select(m => (m.Place, m.Reason, m.Change, m.Balance, m.Note)).ShouldBe([
      ("Publisher", "ReturnedToPublisher", 4, 74, "إذن 7"), ("Warehouse", "ReturnedToPublisher", -4, 31, "إذن 7"),
      ("Publisher", "ReceivedFromPublisher", -30, 70, "إذن 7"), ("Warehouse", "ReceivedFromPublisher", 30, 35, "إذن 7"),
      ("Publisher", "PublisherReport", 100, 100, "إذن 7"), ("Warehouse", "Opening", 5, 5, null)], ignoreOrder: true);
    (await ListMovementsAsync($"publisherId={publisherId}&place=Warehouse&reason=ReceivedFromPublisher"))
      .Select(m => m.BookId).ShouldBe([firstId, secondId], ignoreOrder: true);
  }

  [Fact]
  public async Task OneWrongBookStopsTheWholeDelivery()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 5);
    var otherId = await CreateBookAsync(await CreatePublisherAsync(), 5);
    var scarceId = await CreateBookAsync(publisherId, 1);

    var url = $"/Publishers/{publisherId}/BooksSentBack";
    (await PostForErrorAsync(url, Items((bookId, 1), (otherId, 1))))
      .ShouldBe((HttpStatusCode.BadRequest, "stock.book_of_other_publisher"));
    (await PostForErrorAsync(url, Items((bookId, 1), (bookId, 1))))
      .ShouldBe((HttpStatusCode.BadRequest, "stock.duplicate_book"));
    (await PostForErrorAsync(url, Items((bookId, 1), (999_999, 1))))
      .ShouldBe((HttpStatusCode.BadRequest, "book.not_found"));
    (await PostForErrorAsync(url, Items((bookId, 1), (scarceId, 2))))
      .ShouldBe((HttpStatusCode.BadRequest, "book.insufficient_stock"));
    (await PostForErrorAsync(url, Items())).ShouldBe((HttpStatusCode.BadRequest, "stock.no_books"));
    (await PostAsync(url, Items((bookId, 0)))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    (await GetItemAsync(publisherId, bookId)).Available.ShouldBe(5);
    (await ListMovementsAsync($"bookId={bookId}")).Count.ShouldBe(1);
  }

  [Fact]
  public async Task CopiesOfConfirmedOrdersStayOnHandUntilTheyAreShipped()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 10);
    var cancelledId = await ConfirmOrderAsync(bookId, 2);
    var orderId = await ConfirmOrderAsync(bookId, 4);
    var item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.Reserved, item.OnHand).ShouldBe((4, 6, 10));

    await SendAsync($"/Orders/{cancelledId}/Cancel");
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments",
      new { items = new[] { new { bookId, quantity = 1 } } });
    (await GetItemAsync(publisherId, bookId)).OnHand.ShouldBe(10);
    await SendAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري" });
    item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.Reserved, item.OnHand).ShouldBe((6, 3, 9));

    // One copy is missing from the shelf.
    (await PostForErrorAsync($"/Books/{bookId}/StockCounts", new { counted = 8, expected = 10 }))
      .ShouldBe((HttpStatusCode.BadRequest, "stock.changed_during_count"));
    (await PostForErrorAsync($"/Books/{bookId}/StockCounts", new { counted = 2, expected = 9 }))
      .ShouldBe((HttpStatusCode.BadRequest, "stock.fewer_than_reserved"));
    await SendAsync($"/Books/{bookId}/StockCounts", new { counted = 8, expected = 9 });
    item = await GetItemAsync(publisherId, bookId);
    (item.Available, item.Reserved, item.OnHand).ShouldBe((5, 3, 8));

    var movements = await ListMovementsAsync($"bookId={bookId}");
    movements.Select(m => (m.Reason, m.Change, m.Balance, m.OrderId)).ShouldBe([
      ("Count", -1, 5, null), ("OrderCancelled", 2, 6, cancelledId), ("OrderConfirmed", -4, 4, orderId),
      ("OrderConfirmed", -2, 8, cancelledId), ("Opening", 10, 10, null)]);
    movements[1].OrderNumber.ShouldBe(DocumentNumber.ForOrder(cancelledId));

    var publisher = (await GetAsync<BookStore.UseCases.PagedResult<PublisherInventoryDto>>("/Inventory/Publishers?per_page=100"))
      .Items.Single(p => p.PublisherId == publisherId);
    publisher.ShouldBe(new PublisherInventoryDto(publisherId, publisher.PublisherName, 1, 0, 5, 3, 0));
  }

  [Fact]
  public async Task ABookIsLowFromItsLevelDown()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 5);
    await CreateBookAsync(publisherId, 0); // Nobody watches this one.
    await PutAsync($"/Books/{bookId}/LowStockLevel", new { level = 4 });
    (await ListLowAsync(publisherId)).ShouldBeEmpty();

    await SendAsync($"/Books/{bookId}/StockAdjustments", new { change = -1, reason = "Damaged", note = "بلل" });

    var low = (await ListLowAsync(publisherId)).Single();
    (low.BookId, low.IsLow, low.LowStockLevel).ShouldBe((bookId, true, 4));
    (await GetAsync<BookStore.UseCases.PagedResult<PublisherInventoryDto>>("/Inventory/Publishers?per_page=100"))
      .Items.Single(p => p.PublisherId == publisherId).LowTitles.ShouldBe(1);
    await PutAsync($"/Books/{bookId}/LowStockLevel", new { level = (int?)null });
    (await ListLowAsync(publisherId)).ShouldBeEmpty();

    foreach (var wrong in new object[] { new { change = 1, reason = "Lost" }, new { change = 1, reason = "OrderConfirmed" }, new { change = 0 } })
    {
      (await PostAsync($"/Books/{bookId}/StockAdjustments", wrong)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
  }

  [Fact]
  public async Task WhatStaffDoIsInTheActivityLogOfThePublisher()
  {
    var publisherId = await CreatePublisherAsync();
    var bookId = await CreateBookAsync(publisherId, 5);
    await PutAsync($"/Publishers/{publisherId}/Stock", Items((bookId, 100)));
    await SendAsync($"/Publishers/{publisherId}/Deliveries", Items((bookId, 30)));

    var entries = (await GetAsync<BookStore.UseCases.PagedResult<ActivityDto>>("/Activity?subject=Publisher&per_page=100")).Items
      .Where(e => e.SubjectId == publisherId).ToList();

    entries.Select(e => e.Action).ShouldBe(["stock.received", "stock.publisher_reported", "publisher.added"]);
    entries[0].Details.ShouldBe([new("Copies", null, "30"), new("Notes", null, "إذن 7")]);
    entries[1].Details.ShouldBe([new("Books", null, "1"), new("Notes", null, "إذن 7")]);
  }

  private static object Items(params (int BookId, int Quantity)[] items) =>
    new { items = items.Select(i => new { bookId = i.BookId, quantity = i.Quantity }), note = "إذن 7" };

  private Task<int> CreatePublisherAsync() => CreateAsync("/Publishers", new { name = "دار النشر" });

  private Task<int> CreateBookAsync(int publisherId, int stockQuantity) =>
    CreateAsync("/Books", new { title = "كتاب تجريبي", publisherId, price = 100, stockQuantity });

  private async Task<int> ConfirmOrderAsync(int bookId, int quantity)
  {
    var customerId = await CreateAsync("/Customers", new { name = "مكتبة", type = "Bookstore", address = "القاهرة" });
    var orderId = await CreateAsync("/Orders",
      new { customerId, currency = "EGP", items = new[] { new { bookId, quantity } } });
    await CreateAsync($"/Orders/{orderId}/Confirm");
    return orderId;
  }

  private async Task<InventoryItemDto> GetItemAsync(int publisherId, int bookId) =>
    (await GetAsync<BookStore.UseCases.PagedResult<InventoryItemDto>>($"/Inventory?publisherId={publisherId}")).Items
      .Single(item => item.BookId == bookId);

  private async Task<IReadOnlyList<InventoryItemDto>> ListLowAsync(int publisherId) =>
    (await GetAsync<BookStore.UseCases.PagedResult<InventoryItemDto>>(
      $"/Inventory?only_low=true&publisherId={publisherId}")).Items;

  private async Task<IReadOnlyList<StockMovementDto>> ListMovementsAsync(string filter) =>
    (await GetAsync<BookStore.UseCases.PagedResult<StockMovementDto>>($"/Inventory/Movements?per_page=100&{filter}")).Items;

  private async Task PutAsync(string url, object body)
  {
    var response = await _client.PutAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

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
