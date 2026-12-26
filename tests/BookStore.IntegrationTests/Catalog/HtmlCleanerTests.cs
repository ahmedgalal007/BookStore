using BookStore.Infrastructure.Catalog;

namespace BookStore.IntegrationTests.Catalog;

public class HtmlCleanerTests
{
  private readonly HtmlCleaner _cleaner = new();

  [Fact]
  public void KeepsWhatTheEditorMakes()
  {
    const string html = """
      <h3 dir="auto">عنوان</h3><p dir="auto">نص <strong>مهم</strong> و<em>مائل</em> و<u>مسطر</u><br>English &amp; more</p><ul dir="auto"><li dir="auto"><p dir="auto">أول</p></li></ul><ol start="3"><li><p>ثالث</p></li></ol><blockquote><p>اقتباس</p></blockquote><p><a href="https://example.com/?a=1&amp;b=2">رابط</a></p>
      """;

    _cleaner.Clean(html).ShouldBe(html.Trim());
  }

  [Theory]
  [InlineData("<p>a</p><script>alert(1)</script>", "<p>a</p>")]
  [InlineData("<p onclick=\"alert(1)\" style=\"color:red\" class=\"x\">a</p>", "<p>a</p>")]
  [InlineData("<p><a href=\"javascript:alert(1)\">a</a></p>", "<p><a>a</a></p>")]
  [InlineData("<p><a href=\" java\nscript:alert(1)\">a</a></p>", "<p><a>a</a></p>")]
  [InlineData("<p>a<img src=x onerror=alert(1)></p>", "<p>a</p>")]
  [InlineData("<svg><script>alert(1)</script></svg><p>a</p>", "<p>a</p>")]
  [InlineData("<div><h1>Title</h1><p>a <span onclick=\"x()\">b</span></p></div>", "Title<p>a b</p>")]
  [InlineData("<div><div onclick=\"x()\"><img src=x onerror=alert(1)><b onclick=\"x()\">a</b></div></div>", "<b>a</b>")]
  [InlineData("a < b", "a &lt; b")]
  public void RemovesEverythingElse(string html, string expected) => _cleaner.Clean(html).ShouldBe(expected);

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("<p></p>")]
  [InlineData("<p dir=\"auto\"> &nbsp;<br></p>")]
  [InlineData("<script>alert(1)</script>")]
  public void NoTextIsNoDescription(string? html) => _cleaner.Clean(html).ShouldBeNull();
}
