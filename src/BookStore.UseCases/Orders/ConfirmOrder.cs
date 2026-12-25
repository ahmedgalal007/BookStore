using BookStore.Core.BookAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Orders;

/// <summary>Accepts a pending order: takes its copies out of the stock and issues the invoice.</summary>
public record ConfirmOrderCommand(OrderId OrderId) : ICommand<Result<InvoiceId>>;

public class ConfirmOrderHandler(
  IReadRepository<Order> orders,
  IReadRepository<Book> books,
  IRepository<Invoice> invoices,
  TimeProvider clock) : ICommandHandler<ConfirmOrderCommand, Result<InvoiceId>>
{
  public async ValueTask<Result<InvoiceId>> Handle(ConfirmOrderCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null) return Result.NotFound();

    var confirmed = order.Confirm();
    if (!confirmed.IsSuccess) return confirmed;

    var booksById = (await books.ListAsync(new BooksByIdsSpec(order.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id);

    foreach (var line in order.Lines)
    {
      var reserved = booksById[line.BookId].AdjustStock(-line.Quantity);
      if (!reserved.IsSuccess) return reserved;
    }

    // The repositories share one database context, so this saves the order, the stock and the invoice
    // together or not at all.
    var invoice = await invoices.AddAsync(new Invoice(order, clock.GetUtcNow().UtcDateTime), ct);
    return invoice.Id;
  }
}
