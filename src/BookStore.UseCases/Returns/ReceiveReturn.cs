using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PayoutAggregate;

namespace BookStore.UseCases.Returns;

/// <summary>
/// Records the copies that came back: puts the good ones in the stock, credits all of them on the invoice
/// and takes back the publishers' shares of them.
/// </summary>
public record ReceiveReturnCommand(CustomerReturnId ReturnId, IReadOnlyList<ReceivedCopies> Received) : ICommand<Result>;

public class ReceiveReturnHandler(
  IReadRepository<CustomerReturn> returns,
  IReadRepository<Order> orders,
  IReadRepository<Invoice> invoices,
  IReadRepository<Book> books,
  IRepository<PublisherEarning> earnings,
  TimeProvider clock) : ICommandHandler<ReceiveReturnCommand, Result>
{
  public async ValueTask<Result> Handle(ReceiveReturnCommand command, CancellationToken ct)
  {
    var customerReturn = await returns.GetByIdAsync(command.ReturnId, ct);
    if (customerReturn is null) return Result.NotFound();

    var invoice = await invoices.GetByIdAsync(customerReturn.InvoiceId, ct)
      ?? throw new InvalidOperationException($"Return {command.ReturnId.Value} has no invoice.");
    var now = clock.GetUtcNow().UtcDateTime;
    var received = customerReturn.Receive(command.Received, invoice, now);
    if (!received.IsSuccess) return received;

    var order = await orders.GetByIdAsync(customerReturn.OrderId, ct)
      ?? throw new InvalidOperationException($"Return {command.ReturnId.Value} has no order.");
    order.TakeOutOfReturn(customerReturn.GetItemsNotReceived());

    var booksById = (await books.ListAsync(new BooksByIdsSpec(customerReturn.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id);
    foreach (var line in customerReturn.Lines)
    {
      var restocked = booksById[line.BookId].MoveStock(line.RestockedQuantity, StockReason.CustomerReturn, now,
        order.Id);
      if (!restocked.IsSuccess) return restocked;
    }

    var returnedShares = new List<PublisherEarning>();
    foreach (var line in customerReturn.Lines.Where(line => line.ReceivedQuantity > 0))
    {
      var sale = await earnings.SingleOrDefaultAsync(new PublisherSaleSpec(customerReturn.InvoiceId, line.BookId), ct)
        ?? throw new InvalidOperationException(
          $"Book {line.BookId.Value} of return {command.ReturnId.Value} has no publisher's share.");
      returnedShares.Add(sale.Return(line.ReceivedQuantity, now));
    }

    // Saves the return, the invoice, the order, the stock and the publishers' shares together: the repositories
    // share one database context.
    await earnings.AddRangeAsync(returnedShares, ct);
    return Result.Success();
  }
}
