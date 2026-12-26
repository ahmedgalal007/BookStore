using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Inventory;

/// <param name="BookId">The book.</param>
/// <param name="Change">Copies to add, or a negative number to remove them.</param>
/// <param name="Reason">One of <see cref="StockReason.ForAdjustments"/>.</param>
/// <param name="Note">Anything worth remembering.</param>
public record AdjustStockCommand(BookId BookId, int Change, StockReason Reason, string? Note) : ICommand<Result>;

public class AdjustStockHandler(IRepository<Book> books, TimeProvider clock)
  : ICommandHandler<AdjustStockCommand, Result>
{
  public async ValueTask<Result> Handle(AdjustStockCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    var result = book.MoveStock(command.Change, command.Reason, clock.GetUtcNow().UtcDateTime, note: command.Note);
    if (result.IsSuccess) await books.SaveChangesAsync(ct);
    return result;
  }
}
