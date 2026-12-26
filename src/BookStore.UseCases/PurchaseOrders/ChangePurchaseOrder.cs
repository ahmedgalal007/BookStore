using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.Inventory;

namespace BookStore.UseCases.PurchaseOrders;

/// <summary>Replaces the books and notes of a draft.</summary>
public record ChangePurchaseOrderCommand(PurchaseOrderId PurchaseOrderId, IReadOnlyList<BookQuantity> Items,
  string? Notes) : ICommand<Result>;

public class ChangePurchaseOrderHandler(IRepository<PurchaseOrder> purchaseOrders, IReadRepository<Book> books)
  : ICommandHandler<ChangePurchaseOrderCommand, Result>
{
  public async ValueTask<Result> Handle(ChangePurchaseOrderCommand command, CancellationToken ct)
  {
    var purchaseOrder = await purchaseOrders.GetByIdAsync(command.PurchaseOrderId, ct);
    if (purchaseOrder is null) return Result.NotFound();

    var found = await books.FindOfPublisherAsync(purchaseOrder.PublisherId, command.Items, ct);
    if (!found.IsSuccess) return found.Map();

    var changed = purchaseOrder.Change(command.Items, command.Notes);
    if (changed.IsSuccess) await purchaseOrders.SaveChangesAsync(ct);
    return changed;
  }
}
