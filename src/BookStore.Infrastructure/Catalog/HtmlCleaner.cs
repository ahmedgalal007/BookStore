using BookStore.UseCases.Books;
using Ganss.Xss;

namespace BookStore.Infrastructure.Catalog;

public class HtmlCleaner : IHtmlCleaner
{
  // What the editor in Admin can make. The page itself has the headings above h3.
  private static readonly string[] _tags =
    ["p", "br", "strong", "b", "em", "i", "u", "h3", "h4", "ul", "ol", "li", "blockquote", "a"];

  // Elements whose content isn't text for people. Of all others that aren't allowed, only the tags go.
  private static readonly string[] _tagsRemovedWithContent =
    ["script", "style", "template", "noscript", "iframe", "object", "svg", "math", "head", "title", "textarea", "select"];

  // It can be used by many requests at once, because nothing changes its settings after this.
  private readonly HtmlSanitizer _sanitizer;

  public HtmlCleaner()
  {
    _sanitizer = new HtmlSanitizer(new HtmlSanitizerOptions
    {
      AllowedTags = new HashSet<string>(_tags, StringComparer.OrdinalIgnoreCase),
      AllowedAttributes = new HashSet<string>(["href", "dir", "start"], StringComparer.OrdinalIgnoreCase),
      AllowedSchemes = new HashSet<string>(["http", "https", "mailto"], StringComparer.OrdinalIgnoreCase),
      UriAttributes = new HashSet<string>(["href"], StringComparer.OrdinalIgnoreCase)
    });
    _sanitizer.RemovingTag += (_, e) =>
    {
      if (_tagsRemovedWithContent.Contains(e.Tag.LocalName)) return;

      e.Cancel = true;
      e.Tag.Replace([.. e.Tag.ChildNodes]);
    };
  }

  public string? Clean(string? html)
  {
    if (string.IsNullOrWhiteSpace(html)) return null;

    var body = _sanitizer.SanitizeDom(html).Body;
    return string.IsNullOrWhiteSpace(body?.TextContent) ? null : body.InnerHtml.Trim();
  }
}
