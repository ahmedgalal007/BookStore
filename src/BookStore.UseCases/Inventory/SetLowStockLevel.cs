using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Inventory;

/// <summary>Lists the book as low when no more copies than the level can be sold. Null stops watching it.</summary>
public record SetLowStockLevelCommand(BookId BookId, int? Level) : ICommand<Result>;

public class SetLowStockLevelHandler(IRepository<Book> books) : ICommandHandler<SetLowStockLevelCommand, Result>
{
  public async ValueTask<Result> Handle(SetLowStockLevelCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    book.SetLowStockLevel(command.Level);
    await books.SaveChangesAsync(ct);
    return Result.Success();
  }
}
