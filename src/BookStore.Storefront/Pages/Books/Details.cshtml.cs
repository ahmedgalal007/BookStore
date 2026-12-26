using System.Net;
using System.Text.RegularExpressions;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookStore.Storefront.Pages.Books;

public partial class DetailsModel(ShopApi api, CurrencyChoice currency) : PageModel
{
  private const int SummaryLength = 155;
  private const int RelatedBooks = 6;

  public Book Book { get; private set; } = null!;

  /// <summary>Other books of the same series, or else of the book's first category.</summary>
  public IReadOnlyList<Book> Related { get; private set; } = [];

  /// <summary>The series or category that <see cref="Related"/> comes from.</summary>
  public string? RelatedName { get; private set; }

  /// <summary>The description without its formatting.</summary>
  public string? PlainDescription => Book.Description is null ? null
    : Spaces.Replace(WebUtility.HtmlDecode(Tags.Replace(Blocks.Replace(Book.Description, " "), "")), " ").Trim();

  /// <summary>What search engines may show below the link: the start of the description, or else who made the book.</summary>
  public string Summary
  {
    get
    {
      if (PlainDescription is not { } text)
      {
        return string.Join(" - ", new[] { Book.Title, Book.Author, Book.PublisherName }.OfType<string>());
      }

      if (text.Length <= SummaryLength) return text;

      var lastSpace = text.LastIndexOf(' ', SummaryLength);
      return $"{text[..(lastSpace > 0 ? lastSpace : SummaryLength)]}…";
    }
  }

  [GeneratedRegex("</?(p|h3|h4|ul|ol|li|blockquote|br)\\b[^>]*>")]
  private static partial Regex Blocks { get; }

  [GeneratedRegex("<[^>]*>")]
  private static partial Regex Tags { get; }

  [GeneratedRegex(@"\s+")]
  private static partial Regex Spaces { get; }

  public async Task OnGetAsync(int id)
  {
    Book = await api.GetBookAsync(id, await currency.GetAsync());

    var category = Book.Categories.FirstOrDefault();
    Related = await ListOthersAsync(null, Book.SeriesId);
    RelatedName = Book.SeriesName;
    if (Related.Count > 0) return;

    Related = await ListOthersAsync(category?.Id, null);
    RelatedName = category?.Name;
  }

  private async Task<IReadOnlyList<Book>> ListOthersAsync(int? categoryId, int? seriesId)
  {
    if (categoryId is null && seriesId is null) return [];

    try
    {
      // One more than needed, because the book itself can be among them.
      var books = await api.ListBooksAsync(null, categoryId, null, seriesId, Book.Currency, 1, RelatedBooks + 1);
      return books.Items.Where(book => book.Id != Book.Id).Take(RelatedBooks).ToList();
    }
    catch (ApiException)
    {
      // The book's page is still useful without them.
      return [];
    }
  }
}
