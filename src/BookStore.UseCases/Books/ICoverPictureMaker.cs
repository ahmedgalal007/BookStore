using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Books;

public interface ICoverPictureMaker
{
  /// <summary>Makes a cover from an uploaded JPEG, PNG or WebP file. Returns null when it can't be read as one.</summary>
  BookCover? Make(byte[] file);
}
