using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Books;

/// <param name="BookId">The book.</param>
/// <param name="Change">Copies received, or a negative number for copies lost or returned to the publisher.</param>
public record AdjustStockCommand(BookId BookId, int Change) : ICommand<Result>;

public class AdjustStockHandler(IRepository<Book> books) : ICommandHandler<AdjustStockCommand, Result>
{
  public async ValueTask<Result> Handle(AdjustStockCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    var result = book.AdjustStock(command.Change);
    if (result.IsSuccess) await books.SaveChangesAsync(ct);
    return result;
  }
}
