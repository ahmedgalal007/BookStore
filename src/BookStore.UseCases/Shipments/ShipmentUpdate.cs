using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

internal static class ShipmentUpdate
{
  /// <summary>Changes a shipment and its order, and saves both together.</summary>
  public static async Task<Result> ApplyAsync(
    ShipmentId shipmentId,
    IRepository<Shipment> shipments,
    IReadRepository<Order> orders,
    Func<Shipment, Result> changeShipment,
    Action<Order, IEnumerable<BookQuantity>> changeOrder,
    CancellationToken ct)
  {
    var shipment = await shipments.GetByIdAsync(shipmentId, ct);
    if (shipment is null) return Result.NotFound();

    var changed = changeShipment(shipment);
    if (!changed.IsSuccess) return changed;

    var order = await orders.GetByIdAsync(shipment.OrderId, ct)
      ?? throw new InvalidOperationException($"Shipment {shipmentId.Value} has no order.");
    changeOrder(order, shipment.GetItems());

    await shipments.SaveChangesAsync(ct);
    return Result.Success();
  }
}
