using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.Core.BookAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Books;
using BookStore.UseCases.Shop;
using BookStore.Web.Extensions;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class BookPagesOnPostgres(PostgresFixture fixture) : BookPages(fixture), IClassFixture<PostgresFixture>;

public class BookPagesOnSqlServer(SqlServerFixture fixture) : BookPages(fixture), IClassFixture<SqlServerFixture>;

public class BookPagesOnSqlite(SqliteFixture fixture) : BookPages(fixture), IClassFixture<SqliteFixture>;

/// <summary>What a book's page shows beside its details: the description and the main picture.</summary>
public abstract class BookPages(DatabaseFixture fixture) : IAsyncLifetime
{
  private static readonly byte[] _png = Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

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
  public async Task TheDescriptionIsCleanedAndShownOnlyOnTheBooksPage()
  {
    var (id, publisherId) = await CreateBookAsync("<p onclick=\"x()\">وصف <strong>الكتاب</strong></p><script>alert(1)</script>");

    const string clean = "<p>وصف <strong>الكتاب</strong></p>";
    (await GetBookAsync(id)).Description.ShouldBe(clean);
    (await _visitor.GetFromJsonAsync<ShopBookDto>($"/Shop/Books/{id}", _ct))!.Description.ShouldBe(clean);
    (await _visitor.GetFromJsonAsync<BookStore.UseCases.PagedResult<ShopBookDto>>(
      $"/Shop/Books?publisherId={publisherId}", _ct))!.Items.Single().Description.ShouldBeNull();

    (await UpdateAsync(id, "<p><img src=x onerror=alert(1)>جديد</p>")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetBookAsync(id)).Description.ShouldBe("<p>جديد</p>");
    (await ListActivityAsync(id))[0].Details.ShouldBe([new("Description", null, null)]);

    (await UpdateAsync(id, "<p></p>")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetBookAsync(id)).Description.ShouldBeNull();
  }

  [Fact]
  public async Task ALongDescriptionFitsAndATooLongOneIsRefused()
  {
    var longest = $"<p>{new string('ك', Book.DescriptionMaxLength - 7)}</p>";
    var (id, _) = await CreateBookAsync(longest);
    (await GetBookAsync(id)).Description.ShouldBe(longest);

    var response = await UpdateAsync(id, $"<p>{new string('ك', Book.DescriptionMaxLength)}</p>");

    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await ReadCodeAsync(response)).ShouldBe("book.description_too_long");
  }

  [Fact]
  public async Task ACoverIsShownReplacedAndRemoved()
  {
    var (id, publisherId) = await CreateBookAsync();
    (await GetBookAsync(id)).CoverId.ShouldBeNull();

    (await UploadAsync(id, _png)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    var first = (await GetBookAsync(id)).CoverId.ShouldNotBeNull();
    (await _visitor.GetFromJsonAsync<BookStore.UseCases.PagedResult<ShopBookDto>>(
      $"/Shop/Books?publisherId={publisherId}", _ct))!.Items.Single().CoverId.ShouldBe(first);
    var quote = await _visitor.PostAsJsonAsync("/Shop/Quote",
      new { currency = "EGP", items = new[] { new { bookId = id, quantity = 1 } } }, _ct);
    (await quote.Content.ReadFromJsonAsync<QuoteDto>(_ct))!.Lines.Single().CoverId.ShouldBe(first);
    foreach (var url in new[] { $"/Shop/Covers/{first}", $"/Shop/Covers/{first}?small=true" })
    {
      var picture = await _visitor.GetAsync(url, _ct);
      picture.Content.Headers.ContentType!.MediaType.ShouldBe("image/webp");
      (await picture.Content.ReadAsByteArrayAsync(_ct)).ShouldNotBeEmpty();
    }

    // Saving the form doesn't touch the picture.
    (await UpdateAsync(id, null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetBookAsync(id)).CoverId.ShouldBe(first);

    (await UploadAsync(id, _png)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    var second = (await GetBookAsync(id)).CoverId.ShouldNotBeNull();
    second.ShouldNotBe(first);
    (await _visitor.GetAsync($"/Shop/Covers/{first}", _ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

    (await _admin.DeleteAsync($"/Books/{id}/Cover", _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await _admin.DeleteAsync($"/Books/{id}/Cover", _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await GetBookAsync(id)).CoverId.ShouldBeNull();
    using var scope = fixture.Factory.Services.CreateScope();
    (await scope.ServiceProvider.GetRequiredService<AppDbContext>().BookCovers.AsNoTracking().ToListAsync(_ct))
      .ShouldNotContain(cover => cover.Id.Value == first || cover.Id.Value == second);
    (await ListActivityAsync(id)).Select(e => e.Action)
      .ShouldBe(["book.cover_removed", "book.cover_changed", "book.cover_changed", "book.added"]);
  }

  [Fact]
  public async Task OnlyPicturesCanBeCovers()
  {
    var (id, _) = await CreateBookAsync();

    (await ReadCodeAsync(await UploadAsync(id, "<html>"u8.ToArray()))).ShouldBe("book.cover_not_readable");
    (await ReadCodeAsync(await UploadAsync(id, new byte[SetBookCoverCommand.MaxFileSize + 1])))
      .ShouldBe("book.cover_too_large");
    (await _admin.PutAsync($"/Books/{id}/Cover", new MultipartFormDataContent { { new StringContent("x"), "other" } }, _ct))
      .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await UploadAsync(999999, _png)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    (await _visitor.PutAsync($"/Books/{id}/Cover", FileContent(_png), _ct)).StatusCode
      .ShouldBe(HttpStatusCode.Unauthorized);
    (await GetBookAsync(id)).CoverId.ShouldBeNull();
  }

  private async Task<(int Id, int PublisherId)> CreateBookAsync(string? description = null)
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var id = await CreateAsync("/Books",
      new { title = "كتاب", publisherId, price = 100, currency = "EGP", stockQuantity = 5, description });
    return (id, publisherId);
  }

  private Task<HttpResponseMessage> UpdateAsync(int id, string? description) =>
    _admin.PutAsJsonAsync($"/Books/{id}",
      new { title = "كتاب", price = 100, currency = "EGP", isActive = true, description }, _ct);

  private async Task<BookDto> GetBookAsync(int id) => (await _admin.GetFromJsonAsync<BookDto>($"/Books/{id}", _ct))!;

  private async Task<IReadOnlyList<ActivityDto>> ListActivityAsync(int bookId) =>
    (await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<ActivityDto>>("/Activity?subject=Book&per_page=100", _ct))!
      .Items.Where(e => e.SubjectId == bookId).ToList();

  private Task<HttpResponseMessage> UploadAsync(int id, byte[] file) =>
    _admin.PutAsync($"/Books/{id}/Cover", FileContent(file), _ct);

  private static MultipartFormDataContent FileContent(byte[] file)
  {
    var content = new ByteArrayContent(file);
    content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    return new MultipartFormDataContent { { content, "file", "cover.png" } };
  }

  private async Task<string?> ReadCodeAsync(HttpResponseMessage response) =>
    (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString();

  private async Task<int> CreateAsync(string url, object body)
  {
    var response = await _admin.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }
}
