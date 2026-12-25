using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Returns;

/// <summary>
/// Records the copies that came back: puts the good ones in the stock and credits all of them on the invoice.
/// </summary>
public record ReceiveReturnCommand(CustomerReturnId ReturnId, IReadOnlyList<ReceivedCopies> Received) : ICommand<Result>;

public class ReceiveReturnHandler(
  IRepository<CustomerReturn> returns,
  IReadRepository<Order> orders,
  IReadRepository<Invoice> invoices,
  IReadRepository<Book> books,
  TimeProvider clock) : ICommandHandler<ReceiveReturnCommand, Result>
{
  public async ValueTask<Result> Handle(ReceiveReturnCommand command, CancellationToken ct)
  {
    var customerReturn = await returns.GetByIdAsync(command.ReturnId, ct);
    if (customerReturn is null) return Result.NotFound();

    var invoice = await invoices.GetByIdAsync(customerReturn.InvoiceId, ct)
      ?? throw new InvalidOperationException($"Return {command.ReturnId.Value} has no invoice.");
    var received = customerReturn.Receive(command.Received, invoice, clock.GetUtcNow().UtcDateTime);
    if (!received.IsSuccess) return received;

    var order = await orders.GetByIdAsync(customerReturn.OrderId, ct)
      ?? throw new InvalidOperationException($"Return {command.ReturnId.Value} has no order.");
    order.TakeOutOfReturn(customerReturn.GetItemsNotReceived());

    var booksById = (await books.ListAsync(new BooksByIdsSpec(customerReturn.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id);
    foreach (var line in customerReturn.Lines)
    {
      var restocked = booksById[line.BookId].AdjustStock(line.RestockedQuantity);
      if (!restocked.IsSuccess) return restocked;
    }

    // Saves the return, the invoice, the order and the stock together: the repositories share one database context.
    await returns.SaveChangesAsync(ct);
    return Result.Success();
  }
}
