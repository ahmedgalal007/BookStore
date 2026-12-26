using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookStore.Storefront.Pages;

public class IndexModel(ShopApi api, CurrencyChoice currency) : PageModel
{
  private const int BooksPerPage = 24;

  [BindProperty(SupportsGet = true)] public string? Search { get; set; }
  [BindProperty(SupportsGet = true)] public int? CategoryId { get; set; }
  [BindProperty(SupportsGet = true)] public int? PublisherId { get; set; }
  [BindProperty(SupportsGet = true)] public int? SeriesId { get; set; }

  public PagedList<Book> Books { get; private set; } = null!;
  public IReadOnlyList<Category> Categories { get; private set; } = [];

  public bool IsFiltered => CategoryId is not null || PublisherId is not null || SeriesId is not null
    || !string.IsNullOrWhiteSpace(Search);

  /// <summary>The first page of all books, which welcomes the visitor.</summary>
  public bool IsHome => !IsFiltered && Books.Page == 1;

  /// <summary>The series, publisher or category whose books are shown.</summary>
  public string? FilterName { get; private set; }

  public async Task OnGetAsync([FromQuery(Name = "p")] int pageNumber = 1)
  {
    if (Search?.Length > 100) Search = Search[..100];
    if (CategoryId < 1) CategoryId = null;
    if (PublisherId < 1) PublisherId = null;
    if (SeriesId < 1) SeriesId = null;

    Categories = await api.ListCategoriesAsync();
    Books = await api.ListBooksAsync(Search, CategoryId, PublisherId, SeriesId, await currency.GetAsync(),
      Math.Clamp(pageNumber, 1, 100_000), BooksPerPage);

    var first = Books.Items.FirstOrDefault();
    FilterName = SeriesId is not null ? first?.SeriesName
      : PublisherId is not null ? first?.PublisherName
      : Categories.FirstOrDefault(category => category.Id == CategoryId)?.Name;
  }
}
