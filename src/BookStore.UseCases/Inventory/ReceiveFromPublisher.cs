using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Inventory;

/// <summary>Puts a publisher's delivery in the warehouse.</summary>
/// <param name="PublisherId">The publisher of all the books.</param>
/// <param name="Items">The copies that arrived.</param>
/// <param name="Note">Such as the number of the delivery note.</param>
public record ReceiveFromPublisherCommand(PublisherId PublisherId, IReadOnlyList<BookQuantity> Items, string? Note)
  : ICommand<Result>;

public class ReceiveFromPublisherHandler(IRepository<Book> books, TimeProvider clock)
  : ICommandHandler<ReceiveFromPublisherCommand, Result>
{
  public ValueTask<Result> Handle(ReceiveFromPublisherCommand command, CancellationToken ct)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    return books.ChangeStockAsync(command.PublisherId, command.Items,
      (book, quantity) => book.ReceiveFromPublisher(quantity, now, command.Note), ct);
  }
}
