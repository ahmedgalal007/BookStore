using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Inventory;

/// <summary>Takes copies out of the warehouse that go back to their publisher.</summary>
/// <param name="PublisherId">The publisher of all the books.</param>
/// <param name="Items">The copies that leave.</param>
/// <param name="Note">Such as the number of the document that goes with them.</param>
public record ReturnToPublisherCommand(PublisherId PublisherId, IReadOnlyList<BookQuantity> Items, string? Note)
  : ICommand<Result>;

public class ReturnToPublisherHandler(IRepository<Book> books, TimeProvider clock)
  : ICommandHandler<ReturnToPublisherCommand, Result>
{
  public ValueTask<Result> Handle(ReturnToPublisherCommand command, CancellationToken ct)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    return books.ChangeStockAsync(command.PublisherId, command.Items,
      (book, quantity) => book.ReturnToPublisher(quantity, now, command.Note), ct);
  }
}
