using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using BookStore.Storefront;
using BookStore.Storefront.Api;

namespace BookStore.UnitTests.Storefront;

public class StructuredDataTests
{
  private const string Site = "https://shop.example.com";

  private readonly StructuredData _data = new(Site, "متجر الكتب", "كتب من ناشرين متعددين", "ar");

  private static readonly Book _book = new(7, "الأيام", "طه حسين", "978-0-306-40615-7", 3, "دار المعارف", 4,
    "روائع الأدب", 2, 150.50m, "EGP", true, "<p>سيرة</p>", Guid.Parse("11111111-1111-1111-1111-111111111111"),
    [new(5, "روايات")]);

  [Fact]
  public void DescribesABookForSale()
  {
    var book = Node(_data.ForBook(_book, "سيرة ذاتية"), "#book");

    book["@type"]!.AsArray().Select(type => (string)type!).ShouldBe(["Product", "Book"]);
    ((string)book["name"]!).ShouldBe("الأيام");
    ((string)book["url"]!).ShouldBe($"{Site}/books/7");
    ((string)book["image"]!).ShouldBe($"{Site}/covers/11111111-1111-1111-1111-111111111111");
    ((string)book["author"]!["name"]!).ShouldBe("طه حسين");
    ((string)book["publisher"]!["name"]!).ShouldBe("دار المعارف");
    ((string)book["isPartOf"]!["name"]!).ShouldBe("روائع الأدب");
    ((int)book["position"]!).ShouldBe(2);
    ((string)book["description"]!).ShouldBe("سيرة ذاتية");
    ((string)book["isbn"]!).ShouldBe("9780306406157");
    ((string)book["gtin13"]!).ShouldBe("9780306406157");

    var offer = book["offers"]!;
    ((decimal)offer["price"]!).ShouldBe(150.50m);
    ((string)offer["priceCurrency"]!).ShouldBe("EGP");
    ((string)offer["availability"]!).ShouldBe("https://schema.org/InStock");
    ((string)offer["seller"]!["@id"]!).ShouldBe($"{Site}/#store");
  }

  [Fact]
  public void SaysThatABookIsOutOfStock()
  {
    var book = Node(_data.ForBook(_book with { IsInStock = false }, null), "#book");

    ((string)book["offers"]!["availability"]!).ShouldBe("https://schema.org/OutOfStock");
  }

  [Theory]
  [InlineData(null)]
  [InlineData(0)]
  public void ABookWithoutAPriceIsNoProduct(int? price)
  {
    var book = Node(_data.ForBook(_book with { Price = price }, null), "#book");

    ((string)book["@type"]!).ShouldBe("Book");
    book.ContainsKey("offers").ShouldBeFalse();
    book.ContainsKey("gtin13").ShouldBeFalse();
    ((string)book["isbn"]!).ShouldBe("9780306406157");
  }

  [Fact]
  public void LeavesOutWhatABookDoesNotHave()
  {
    var bare = new Book(8, "كتاب", null, "123", 3, "دار المعارف", null, null, null, 10, "EGP", true, null, null, []);
    var nodes = _data.ForBook(bare, null);
    var book = Node(nodes, "#book");

    foreach (var name in new[] { "author", "isbn", "gtin13", "isPartOf", "position", "genre", "description", "image" })
    {
      book.ContainsKey(name).ShouldBeFalse(name);
    }

    // Without a category, the path leads through the publisher.
    var steps = Node(nodes, "#breadcrumb")["itemListElement"]!.AsArray();
    steps.Select(step => (string)step!["item"]!)
      .ShouldBe([$"{Site}/", $"{Site}/?publisherId=3", $"{Site}/books/8"]);
  }

  [Fact]
  public void NumbersTheBooksOfALaterPageAfterTheEarlierOnes()
  {
    var nodes = _data.ForBookList("روايات", new([_book], 2, 25, 2), 24, null, 5, null, null);
    var page = Node(nodes, "#page");

    ((string)page["@type"]!).ShouldBe("CollectionPage");
    ((string)page["url"]!).ShouldBe($"{Site}/?categoryId=5&p=2");
    ((int)page["mainEntity"]!["numberOfItems"]!).ShouldBe(25);
    ((int)page["mainEntity"]!["itemListElement"]![0]!["position"]!).ShouldBe(25);
  }

  [Fact]
  public void HomeHasNoPathAndAnEmptySearchHasNoList()
  {
    _data.ForBookList("كل الكتب", new([_book], 1, 1, 1), 24, null, null, null, null).Count.ShouldBe(1);

    var search = Node(_data.ForBookList("نتائج", new([], 1, 0, 0), 24, "a&b", null, null, null), "#page");
    ((string)search["@type"]!).ShouldBe("SearchResultsPage");
    ((string)search["url"]!).ShouldBe($"{Site}/?search=a%26b");
    search.ContainsKey("mainEntity").ShouldBeFalse();
  }

  [Fact]
  public void ATitleCannotCloseTheScript()
  {
    const string title = "</script><script>alert(1)</script>";
    using var writer = new StringWriter();
    _data.ToHtml(_data.ForBook(_book with { Title = title }, null)).WriteTo(writer, HtmlEncoder.Default);

    const string start = "<script type=\"application/ld+json\">";
    const string end = "</script>";
    var html = writer.ToString();
    html.ShouldStartWith(start);
    html.IndexOf(end, StringComparison.Ordinal).ShouldBe(html.Length - end.Length);
    html.ShouldContain("طه حسين");

    var graph = JsonNode.Parse(html[start.Length..^end.Length])!["@graph"]!.AsArray();
    ((string)graph[3]!["name"]!).ShouldBe(title);
  }

  private static JsonObject Node(IEnumerable<JsonObject> nodes, string idEnd) =>
    nodes.Single(node => ((string)node["@id"]!).EndsWith(idEnd, StringComparison.Ordinal));
}
