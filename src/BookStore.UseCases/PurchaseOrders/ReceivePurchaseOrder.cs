using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.Inventory;

namespace BookStore.UseCases.PurchaseOrders;

/// <summary>Puts a delivery for the order in the warehouse. The rest can arrive later.</summary>
/// <param name="PurchaseOrderId">The order.</param>
/// <param name="Items">The copies that arrived.</param>
/// <param name="Note">Such as the number of the delivery note.</param>
public record ReceivePurchaseOrderCommand(PurchaseOrderId PurchaseOrderId, IReadOnlyList<BookQuantity> Items,
  string? Note) : ICommand<Result>;

public class ReceivePurchaseOrderHandler(
  IReadRepository<PurchaseOrder> purchaseOrders,
  IRepository<Book> books,
  TimeProvider clock) : ICommandHandler<ReceivePurchaseOrderCommand, Result>
{
  public async ValueTask<Result> Handle(ReceivePurchaseOrderCommand command, CancellationToken ct)
  {
    var purchaseOrder = await purchaseOrders.GetByIdAsync(command.PurchaseOrderId, ct);
    if (purchaseOrder is null) return Result.NotFound();

    var received = purchaseOrder.Receive(command.Items);
    if (!received.IsSuccess) return received;

    // Saves the order and the stock together: the repositories share one database context.
    var now = clock.GetUtcNow().UtcDateTime;
    return await books.ChangeStockAsync(purchaseOrder.PublisherId, command.Items,
      (book, quantity) => book.ReceiveFromPublisher(quantity, now, command.Note, purchaseOrder.Id), ct);
  }
}
