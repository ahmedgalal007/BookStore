using BookStore.Core;
using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Inventory;

/// <summary>Records how many copies are really in the warehouse, with those that confirmed orders wait for.</summary>
/// <param name="BookId">The book.</param>
/// <param name="Counted">The copies on the shelf.</param>
/// <param name="Expected">
/// The copies that the person was told should be there. If that has changed meanwhile, copies came or left during the
/// count, so its result can't be trusted.
/// </param>
/// <param name="Note">Why it differs, if known.</param>
public record CountStockCommand(BookId BookId, int Counted, int Expected, string? Note) : ICommand<Result>;

public class CountStockHandler(IRepository<Book> books, IInventoryQueryService inventory, TimeProvider clock)
  : ICommandHandler<CountStockCommand, Result>
{
  public async ValueTask<Result> Handle(CountStockCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    var reserved = await inventory.GetReservedAsync(book.Id, ct);
    if (book.StockQuantity + reserved != command.Expected)
    {
      return BusinessRule.Broken("stock.changed_during_count",
        $"There should be {book.StockQuantity + reserved} copies now, not {command.Expected}.");
    }

    var result = book.CountStock(command.Counted, reserved, clock.GetUtcNow().UtcDateTime, command.Note);
    if (result.IsSuccess) await books.SaveChangesAsync(ct);
    return result;
  }
}
