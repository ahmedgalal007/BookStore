using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Books;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Shop;
using BookStore.Web.Extensions;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class BookCategoriesOnPostgres(PostgresFixture fixture)
  : BookCategories(fixture), IClassFixture<PostgresFixture>;

public class BookCategoriesOnSqlServer(SqlServerFixture fixture)
  : BookCategories(fixture), IClassFixture<SqlServerFixture>;

public class BookCategoriesOnSqlite(SqliteFixture fixture) : BookCategories(fixture), IClassFixture<SqliteFixture>;

/// <summary>Categories of books, and of series for all their books.</summary>
public abstract class BookCategories(DatabaseFixture fixture) : IAsyncLifetime
{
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
  public async Task ABookIsInItsOwnCategoriesAndThoseOfItsSeries()
  {
    var (novels, novelsName) = await CreateCategoryAsync();
    var (children, childrenName) = await CreateCategoryAsync();
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var seriesId = await CreateAsync("/Series", new { publisherId, name = "سلسلة", categoryIds = new[] { children } });
    var inSeries = await CreateBookAsync(publisherId, [novels, children, novels], seriesId);
    var alone = await CreateBookAsync(publisherId, [novels]);

    var book = await GetBookAsync(inSeries);
    book.Categories.ShouldBe([new(novels, novelsName), new(children, childrenName)], ignoreOrder: true);
    book.SeriesCategories.ShouldBe([new(children, childrenName)]);
    var onSale = (await _visitor.GetFromJsonAsync<ShopBookDto>($"/Shop/Books/{inSeries}", _ct))!;
    onSale.Categories.ShouldBe([new(novels, novelsName), new(children, childrenName)], ignoreOrder: true);

    (await ListIdsAsync(novels)).ShouldBe([inSeries, alone], ignoreOrder: true);
    (await ListIdsAsync(children)).ShouldBe([inSeries]);

    // Out of its own category, it is still in the one of its series.
    (await UpdateBookAsync(inSeries, [], seriesId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetBookAsync(inSeries)).Categories.ShouldBeEmpty();
    (await ListIdsAsync(novels)).ShouldBe([alone]);
    (await ListIdsAsync(children)).ShouldBe([inSeries]);

    (await ListCategoriesAsync(_admin, "/Categories")).ShouldContain(new CategoryDto(children, childrenName, 1));
  }

  [Fact]
  public async Task ASeriesCanBeRenamedAndPutInOtherCategories()
  {
    var (first, _) = await CreateCategoryAsync();
    var (second, secondName) = await CreateCategoryAsync();
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var seriesId = await CreateAsync("/Series", new { publisherId, name = "قديم", categoryIds = new[] { first } });

    var changed = new { name = "جديد", categoryIds = new[] { second } };
    (await _admin.PutAsJsonAsync($"/Series/{seriesId}", changed, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await _admin.PutAsJsonAsync($"/Series/{seriesId}", changed, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var series = (await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<BookSeriesDto>>(
      $"/Series?publisherId={publisherId}", _ct))!.Items.Single();
    series.Name.ShouldBe("جديد");
    series.Categories.ShouldBe([new(second, secondName)]);
    var entries = (await ListActivityAsync("Publisher")).Where(e => e.SubjectId == publisherId).ToList();
    entries.Select(e => e.Action).ShouldBe(["series.changed", "series.added", "publisher.added"]);
    entries[0].Details.ShouldBe([new("Series", "قديم", "جديد"), new("Categories", null, null)]);
    (await _admin.PutAsJsonAsync("/Series/999999", changed, _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  [Fact]
  public async Task TheStorefrontListsOnlyCategoriesWithBooksForSale()
  {
    var (empty, _) = await CreateCategoryAsync();
    var (hidden, _) = await CreateCategoryAsync();
    var (shown, shownName) = await CreateCategoryAsync();
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var notSold = await CreateBookAsync(publisherId, [hidden, shown]);
    (await UpdateBookAsync(notSold, [hidden, shown], isActive: false)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    await CreateBookAsync(publisherId, [shown]);

    var categories = await ListCategoriesAsync(_visitor, "/Shop/Categories");

    categories.ShouldContain(new CategoryDto(shown, shownName, 1));
    categories.ShouldNotContain(category => category.Id == empty || category.Id == hidden);
  }

  [Fact]
  public async Task DeletingACategoryKeepsItsBooksAndSeries()
  {
    var (id, name) = await CreateCategoryAsync();
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var seriesId = await CreateAsync("/Series", new { publisherId, name = "سلسلة", categoryIds = new[] { id } });
    var bookId = await CreateBookAsync(publisherId, [id], seriesId);

    (await _admin.DeleteAsync($"/Categories/{id}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var book = await GetBookAsync(bookId);
    book.SeriesId.ShouldBe(seriesId);
    book.Categories.ShouldBeEmpty();
    book.SeriesCategories.ShouldBeEmpty();
    (await _admin.DeleteAsync($"/Categories/{id}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    var entries = (await ListActivityAsync("Category")).Where(e => e.SubjectId == id).ToList();
    entries.Select(e => (e.Action, e.SubjectText)).ShouldBe([("category.deleted", name), ("category.added", name)]);
  }

  [Fact]
  public async Task NamesAreUnique()
  {
    var (first, firstName) = await CreateCategoryAsync();
    var (second, _) = await CreateCategoryAsync();
    var same = new { name = $" {firstName.ToUpperInvariant()} " };

    (await ReadCodeAsync(await _admin.PostAsJsonAsync("/Categories", same, _ct))).ShouldBe("category.name_taken");
    (await ReadCodeAsync(await _admin.PutAsJsonAsync($"/Categories/{second}", same, _ct)))
      .ShouldBe("category.name_taken");
    (await _admin.PutAsJsonAsync($"/Categories/{first}", same, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var entry = (await ListActivityAsync("Category")).First(e => e.SubjectId == first);
    entry.Action.ShouldBe("category.renamed");
    entry.Details.ShouldBe([new("Name", firstName, firstName.ToUpperInvariant())]);
  }

  [Fact]
  public async Task WrongCategoriesAreRefused()
  {
    var (id, _) = await CreateCategoryAsync();
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var bookId = await CreateBookAsync(publisherId, [id]);

    (await ReadCodeAsync(await UpdateBookAsync(bookId, [id, 999999]))).ShouldBe("category.not_found");
    (await UpdateBookAsync(bookId, [0])).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await UpdateBookAsync(bookId, [.. Enumerable.Range(1, 11)])).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await GetBookAsync(bookId)).Categories.Single().Id.ShouldBe(id);
  }

  [Fact]
  public async Task TheActivityLogShowsThatABooksCategoriesChanged()
  {
    var (first, _) = await CreateCategoryAsync();
    var (second, _) = await CreateCategoryAsync();
    var bookId = await CreateBookAsync(await CreateAsync("/Publishers", new { name = "ناشر" }), [first]);

    await UpdateBookAsync(bookId, [first]); // Changes nothing.
    await UpdateBookAsync(bookId, [second]);

    var entries = (await ListActivityAsync("Book")).Where(e => e.SubjectId == bookId).ToList();
    entries.Select(e => e.Action).ShouldBe(["book.changed", "book.added"]);
    entries[0].Details.ShouldBe([new("Categories", null, null)]);
  }

  private async Task<(int Id, string Name)> CreateCategoryAsync()
  {
    var name = $"تصنيف {Guid.NewGuid():N}";
    return (await CreateAsync("/Categories", new { name }), name);
  }

  private Task<int> CreateBookAsync(int publisherId, int[] categoryIds, int? seriesId = null) =>
    CreateAsync("/Books",
      new { title = "كتاب", publisherId, seriesId, price = 100, currency = "EGP", stockQuantity = 5, categoryIds });

  private Task<HttpResponseMessage> UpdateBookAsync(int id, int[] categoryIds, int? seriesId = null,
    bool isActive = true) =>
    _admin.PutAsJsonAsync($"/Books/{id}",
      new { title = "كتاب", seriesId, price = 100, currency = "EGP", isActive, categoryIds }, _ct);

  private async Task<BookDto> GetBookAsync(int id) => (await _admin.GetFromJsonAsync<BookDto>($"/Books/{id}", _ct))!;

  /// <summary>The books that staff and visitors find in the category, which have to be the same.</summary>
  private async Task<IReadOnlyList<int>> ListIdsAsync(int categoryId)
  {
    var forStaff = (await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<BookDto>>(
      $"/Books?categoryId={categoryId}", _ct))!;
    var forVisitors = (await _visitor.GetFromJsonAsync<BookStore.UseCases.PagedResult<ShopBookDto>>(
      $"/Shop/Books?categoryId={categoryId}", _ct))!;
    var ids = forStaff.Items.Select(book => book.Id).ToList();
    forStaff.TotalCount.ShouldBe(ids.Count);
    forVisitors.Items.Select(book => book.Id).ShouldBe(ids);
    return ids;
  }

  private async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(HttpClient client, string url) =>
    (await client.GetFromJsonAsync<IReadOnlyList<CategoryDto>>(url, _ct))!;

  private async Task<IReadOnlyList<ActivityDto>> ListActivityAsync(string subject) =>
    (await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<ActivityDto>>(
      $"/Activity?subject={subject}&per_page=100", _ct))!.Items;

  private async Task<string?> ReadCodeAsync(HttpResponseMessage response) =>
    (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString();

  private async Task<int> CreateAsync(string url, object body)
  {
    var response = await _admin.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }
}
