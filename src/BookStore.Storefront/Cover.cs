namespace BookStore.Storefront;

/// <summary>What the _Cover partial needs to show a book's picture, or a drawn cover when it has none.</summary>
public record Cover(int BookId, string? Title, string? Author, Guid? PictureId, bool IsSmall)
{
  private const int Colours = 6;

  /// <summary>Which of the drawn covers in site.css the book gets. It stays the same on every page.</summary>
  public int Colour => BookId % Colours;
}
