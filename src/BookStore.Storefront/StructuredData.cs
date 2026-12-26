using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront;

/// <summary>
/// Describes the pages to search engines, as JSON-LD with the vocabulary of https://schema.org.
/// It may only say what the visitor also sees on the page, or search engines can ignore the whole site's data.
/// </summary>
/// <param name="siteUrl">The storefront's public address, without a slash at the end.</param>
public class StructuredData(string siteUrl, string siteName, string siteDescription, string language)
{
  private const int DescriptionLength = 5000;

  // Escapes < and &, so that no title can close the script element. Arabic stays readable.
  private static readonly JsonSerializerOptions _json = new()
  {
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
  };

  public static StructuredData Create(IServiceProvider services)
  {
    var l = services.GetRequiredService<IStringLocalizer<SharedResource>>();
    var siteUrl = services.GetRequiredService<IConfiguration>()["Shop:StorefrontUrl"];
    if (string.IsNullOrWhiteSpace(siteUrl))
    {
      var request = services.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request;
      siteUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
    }

    return new(siteUrl.TrimEnd('/'), l["AppName"], l["WelcomeText"], CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
  }

  /// <summary>For a page that has nothing special to say. The path has no query, because that can hold a secret.</summary>
  public IReadOnlyList<JsonObject> ForPage(string title, string path, string type = "WebPage") =>
    [Page(type, title, siteUrl + path)];

  /// <param name="heading">The page's heading, which names the category, publisher or series that is open.</param>
  public IReadOnlyList<JsonObject> ForBookList(string heading, PagedList<Book> books, int booksPerPage, string? search,
    int? categoryId, int? publisherId, int? seriesId)
  {
    var isFiltered = search is not null || categoryId is not null || publisherId is not null || seriesId is not null;
    var url = ListUrl(search, categoryId, publisherId, seriesId, books.Page);
    var page = Page(search is null ? "CollectionPage" : "SearchResultsPage", heading, url);

    if (books.Items.Count > 0)
    {
      var before = (books.Page - 1) * booksPerPage;
      page["mainEntity"] = new JsonObject
      {
        ["@type"] = "ItemList",
        ["numberOfItems"] = books.TotalCount,
        ["itemListElement"] = new JsonArray([.. books.Items.Select((book, index) => new JsonObject
        {
          ["@type"] = "ListItem",
          ["position"] = before + index + 1,
          ["name"] = book.Title,
          ["url"] = BookUrl(book.Id)
        })])
      };
    }

    if (!isFiltered) return [page];

    var trail = Trail(url, (siteName, $"{siteUrl}/"), (heading, url));
    page["breadcrumb"] = Reference(trail);
    return [page, trail];
  }

  /// <param name="description">The book's description as plain text.</param>
  public IReadOnlyList<JsonObject> ForBook(Book book, string? description)
  {
    var url = BookUrl(book.Id);
    var item = Describe(book, description, url);

    var parent = book.Categories.FirstOrDefault() is { } category
      ? (category.Name, ListUrl(categoryId: category.Id))
      : (book.PublisherName, ListUrl(publisherId: book.PublisherId));
    var trail = Trail(url, (siteName, $"{siteUrl}/"), parent, (book.Title, url));

    var page = Page("ItemPage", book.Title, url);
    page["mainEntity"] = Reference(item);
    page["breadcrumb"] = Reference(trail);
    return [page, item, trail];
  }

  /// <summary>The script element for the page, which also describes the shop and its site.</summary>
  public IHtmlContent ToHtml(IEnumerable<JsonObject> nodes)
  {
    var store = Store();
    store["description"] = siteDescription;

    var site = new JsonObject
    {
      ["@type"] = "WebSite",
      ["@id"] = $"{siteUrl}/#website",
      ["name"] = siteName,
      ["url"] = $"{siteUrl}/",
      ["publisher"] = Reference(store)
    };

    var data = new JsonObject
    {
      ["@context"] = "https://schema.org",
      ["@graph"] = new JsonArray([store, site, .. nodes])
    };
    return new HtmlString($"<script type=\"application/ld+json\">{data.ToJsonString(_json)}</script>");
  }

  private JsonObject Describe(Book book, string? description, string url)
  {
    // Google reports a Product without a price as an error, so such a book is only a Book.
    var price = book.Price > 0 ? book.Price : null;
    var item = new JsonObject
    {
      ["@type"] = price is null ? "Book" : new JsonArray("Product", "Book"),
      ["@id"] = $"{url}#book",
      ["name"] = book.Title,
      ["url"] = url,
      ["publisher"] = new JsonObject { ["@type"] = "Organization", ["name"] = book.PublisherName }
    };

    if (book.CoverId is { } cover) item["image"] = $"{siteUrl}/covers/{cover}";
    if (book.Author is not null) item["author"] = new JsonObject { ["@type"] = "Person", ["name"] = book.Author };
    if (!string.IsNullOrEmpty(description))
    {
      item["description"] = Shorten(description);
    }

    if (book.Categories.Count > 0)
    {
      item["genre"] = new JsonArray([.. book.Categories.Select(category => JsonValue.Create(category.Name))]);
    }

    if (Isbn.ToIsbn13(book.Isbn) is { } isbn)
    {
      item["isbn"] = isbn;
      if (price is not null) item["gtin13"] = isbn;
    }

    if (book.SeriesId is not null)
    {
      item["isPartOf"] = new JsonObject
      {
        ["@type"] = "BookSeries",
        ["name"] = book.SeriesName,
        ["url"] = ListUrl(seriesId: book.SeriesId)
      };
      if (book.NumberInSeries is not null) item["position"] = book.NumberInSeries;
    }

    if (price is not null)
    {
      item["offers"] = new JsonObject
      {
        ["@type"] = "Offer",
        ["url"] = url,
        ["price"] = price,
        ["priceCurrency"] = book.Currency,
        ["availability"] = book.IsInStock ? "https://schema.org/InStock" : "https://schema.org/OutOfStock",
        ["itemCondition"] = "https://schema.org/NewCondition",
        ["seller"] = Store()
      };
    }

    return item;
  }

  private static string Shorten(string text)
  {
    if (text.Length <= DescriptionLength) return text;

    var lastSpace = text.LastIndexOf(' ', DescriptionLength);
    return text[..(lastSpace > 0 ? lastSpace : DescriptionLength)];
  }

  private JsonObject Store() => new()
  {
    ["@type"] = "OnlineStore",
    ["@id"] = $"{siteUrl}/#store",
    ["name"] = siteName,
    ["url"] = $"{siteUrl}/"
  };

  private JsonObject Page(string type, string title, string url) => new()
  {
    ["@type"] = type,
    ["@id"] = $"{url}#page",
    ["name"] = title,
    ["url"] = url,
    ["inLanguage"] = language,
    ["isPartOf"] = new JsonObject { ["@id"] = $"{siteUrl}/#website" }
  };

  private static JsonObject Trail(string pageUrl, params (string Name, string Url)[] steps) => new()
  {
    ["@type"] = "BreadcrumbList",
    ["@id"] = $"{pageUrl}#breadcrumb",
    ["itemListElement"] = new JsonArray([.. steps.Select((step, index) => new JsonObject
    {
      ["@type"] = "ListItem",
      ["position"] = index + 1,
      ["name"] = step.Name,
      ["item"] = step.Url
    })])
  };

  private static JsonObject Reference(JsonObject node) => new() { ["@id"] = node["@id"]!.GetValue<string>() };

  private string BookUrl(int id) => $"{siteUrl}/books/{id.ToString(CultureInfo.InvariantCulture)}";

  private string ListUrl(string? search = null, int? categoryId = null, int? publisherId = null, int? seriesId = null,
    int page = 1)
  {
    var query = new Dictionary<string, string?>
    {
      ["search"] = search,
      ["categoryId"] = categoryId?.ToString(CultureInfo.InvariantCulture),
      ["publisherId"] = publisherId?.ToString(CultureInfo.InvariantCulture),
      ["seriesId"] = seriesId?.ToString(CultureInfo.InvariantCulture),
      ["p"] = page > 1 ? page.ToString(CultureInfo.InvariantCulture) : null
    };
    return QueryHelpers.AddQueryString($"{siteUrl}/", query);
  }
}
