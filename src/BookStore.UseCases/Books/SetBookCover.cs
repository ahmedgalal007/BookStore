using BookStore.Core;
using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Books;

/// <summary>Gives a book its main picture, instead of the one it had.</summary>
public record SetBookCoverCommand(BookId BookId, byte[] File) : ICommand<Result>
{
  public const int MaxFileSize = 10 * 1024 * 1024;
}

public class SetBookCoverHandler(
  IRepository<Book> books,
  IRepository<BookCover> covers,
  ICoverPictureMaker pictures) : ICommandHandler<SetBookCoverCommand, Result>
{
  public async ValueTask<Result> Handle(SetBookCoverCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    if (pictures.Make(command.File) is not { } cover)
    {
      return BusinessRule.Broken("book.cover_not_readable", "The file is not a JPEG, PNG or WebP picture.");
    }

    var oldId = book.CoverId;
    book.SetCover(cover);

    // The repositories share one database context, so this saves the book too.
    await covers.AddAsync(cover, ct);
    await covers.DeleteCoverAsync(oldId, ct);
    return Result.Success();
  }
}
