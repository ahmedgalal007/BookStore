namespace BookStore.Core.BookAggregate;

/// <summary>
/// The main picture of a book, in two sizes. It is apart from <see cref="Book"/> so that reading books doesn't read
/// their pictures. It never changes: a new picture is a new cover.
/// </summary>
public class BookCover : EntityBase<BookCover, BookCoverId>, IAggregateRoot
{
  public const string ContentType = "image/webp";

  /// <summary>For the book's page.</summary>
  public byte[] Large { get; private set; } = null!;

  /// <summary>For lists.</summary>
  public byte[] Small { get; private set; } = null!;

  private BookCover() { }

  public BookCover(byte[] large, byte[] small)
  {
    Id = BookCoverId.From(Guid.CreateVersion7());
    Large = large;
    Small = small;
  }
}
