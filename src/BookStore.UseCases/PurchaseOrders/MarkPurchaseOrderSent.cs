using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UseCases.PurchaseOrders;

/// <summary>Records that staff gave the order to the publisher. The system itself sends nothing.</summary>
/// <param name="PurchaseOrderId">The draft.</param>
/// <param name="ExpectedOn">The day of the delivery, if one was agreed.</param>
public record MarkPurchaseOrderSentCommand(PurchaseOrderId PurchaseOrderId, DateOnly? ExpectedOn) : ICommand<Result>;

public class MarkPurchaseOrderSentHandler(IRepository<PurchaseOrder> purchaseOrders, TimeProvider clock)
  : ICommandHandler<MarkPurchaseOrderSentCommand, Result>
{
  public async ValueTask<Result> Handle(MarkPurchaseOrderSentCommand command, CancellationToken ct)
  {
    var purchaseOrder = await purchaseOrders.GetByIdAsync(command.PurchaseOrderId, ct);
    if (purchaseOrder is null) return Result.NotFound();

    var sent = purchaseOrder.MarkSent(command.ExpectedOn, clock.GetUtcNow().UtcDateTime);
    if (sent.IsSuccess) await purchaseOrders.SaveChangesAsync(ct);
    return sent;
  }
}
