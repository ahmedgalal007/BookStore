using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.Inventory;

namespace BookStore.UseCases.PurchaseOrders;

/// <summary>Starts a draft of an order to a publisher.</summary>
/// <param name="PublisherId">The publisher of all the books.</param>
/// <param name="Items">The copies to order.</param>
/// <param name="Notes">For the publisher.</param>
public record CreatePurchaseOrderCommand(PublisherId PublisherId, IReadOnlyList<BookQuantity> Items, string? Notes)
  : ICommand<Result<PurchaseOrderId>>;

public class CreatePurchaseOrderHandler(
  IRepository<PurchaseOrder> purchaseOrders,
  IReadRepository<Book> books,
  TimeProvider clock) : ICommandHandler<CreatePurchaseOrderCommand, Result<PurchaseOrderId>>
{
  public async ValueTask<Result<PurchaseOrderId>> Handle(CreatePurchaseOrderCommand command, CancellationToken ct)
  {
    var found = await books.FindOfPublisherAsync(command.PublisherId, command.Items, ct);
    if (!found.IsSuccess) return found.Map();

    var purchaseOrder = await purchaseOrders.AddAsync(
      new PurchaseOrder(command.PublisherId, command.Items, command.Notes, clock.GetUtcNow().UtcDateTime), ct);
    return purchaseOrder.Id;
  }
}
