using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UseCases.PurchaseOrders;

/// <summary>Stops waiting for the copies that haven't arrived.</summary>
public record CancelPurchaseOrderCommand(PurchaseOrderId PurchaseOrderId) : ICommand<Result>;

public class CancelPurchaseOrderHandler(IRepository<PurchaseOrder> purchaseOrders)
  : ICommandHandler<CancelPurchaseOrderCommand, Result>
{
  public async ValueTask<Result> Handle(CancelPurchaseOrderCommand command, CancellationToken ct)
  {
    var purchaseOrder = await purchaseOrders.GetByIdAsync(command.PurchaseOrderId, ct);
    if (purchaseOrder is null) return Result.NotFound();

    var cancelled = purchaseOrder.Cancel();
    if (cancelled.IsSuccess) await purchaseOrders.SaveChangesAsync(ct);
    return cancelled;
  }
}
