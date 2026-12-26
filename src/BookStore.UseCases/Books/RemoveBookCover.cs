using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Books;

public record RemoveBookCoverCommand(BookId BookId) : ICommand<Result>;

public class RemoveBookCoverHandler(IRepository<Book> books, IRepository<BookCover> covers)
  : ICommandHandler<RemoveBookCoverCommand, Result>
{
  public async ValueTask<Result> Handle(RemoveBookCoverCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    var oldId = book.CoverId;
    book.SetCover(null);
    await books.SaveChangesAsync(ct);
    await covers.DeleteCoverAsync(oldId, ct);
    return Result.Success();
  }
}

internal static class BookCoverRemoval
{
  /// <summary>Deletes a picture that no book uses any more.</summary>
  public static async Task DeleteCoverAsync(this IRepository<BookCover> covers, BookCoverId? id, CancellationToken ct)
  {
    if (id is { } coverId && await covers.GetByIdAsync(coverId, ct) is { } cover) await covers.DeleteAsync(cover, ct);
  }
}
