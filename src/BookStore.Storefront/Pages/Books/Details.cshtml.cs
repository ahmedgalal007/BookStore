using System.Net;
using System.Text.RegularExpressions;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookStore.Storefront.Pages.Books;

public partial class DetailsModel(ShopApi api, CurrencyChoice currency) : PageModel
{
  private const int SummaryLength = 155;

  public Book Book { get; private set; } = null!;

  /// <summary>What search engines may show below the link: the start of the description, or else who made the book.</summary>
  public string Summary
  {
    get
    {
      if (Book.Description is null)
      {
        return string.Join(" - ", new[] { Book.Title, Book.Author, Book.PublisherName }.OfType<string>());
      }

      var text = Spaces.Replace(WebUtility.HtmlDecode(Tags.Replace(Blocks.Replace(Book.Description, " "), "")), " ").Trim();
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

  public async Task OnGetAsync(int id) => Book = await api.GetBookAsync(id, await currency.GetAsync());
}
