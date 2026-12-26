namespace BookStore.UseCases.Books;

public interface IHtmlCleaner
{
  /// <summary>
  /// Keeps the formatting that a description may have and removes everything else, scripts above all.
  /// Returns null when no text is left.
  /// </summary>
  string? Clean(string? html);
}
