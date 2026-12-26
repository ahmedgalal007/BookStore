using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Inventory;

/// <summary>Records how many copies the publisher says it has. Other books of the publisher stay as they are.</summary>
/// <param name="PublisherId">The publisher of all the books.</param>
/// <param name="Items">The copies of each book, which can be zero.</param>
/// <param name="Note">Such as who said it.</param>
public record ReportPublisherStockCommand(PublisherId PublisherId, IReadOnlyList<BookQuantity> Items, string? Note)
  : ICommand<Result>;

public class ReportPublisherStockHandler(IRepository<Book> books, TimeProvider clock)
  : ICommandHandler<ReportPublisherStockCommand, Result>
{
  public ValueTask<Result> Handle(ReportPublisherStockCommand command, CancellationToken ct)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    return books.ChangeStockAsync(command.PublisherId, command.Items, (book, quantity) =>
    {
      book.ReportPublisherStock(quantity, now, command.Note);
      return Result.Success();
    }, ct);
  }
}
