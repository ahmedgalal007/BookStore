using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

/// <summary>Drops a parcel that hasn't left. Its copies stay reserved for the order.</summary>
public record CancelShipmentCommand(ShipmentId ShipmentId) : ICommand<Result>;

public class CancelShipmentHandler(IRepository<Shipment> shipments, IReadRepository<Order> orders)
  : ICommandHandler<CancelShipmentCommand, Result>
{
  public async ValueTask<Result> Handle(CancelShipmentCommand command, CancellationToken ct) =>
    await ShipmentUpdate.ApplyAsync(command.ShipmentId, shipments, orders,
      shipment => shipment.Cancel(),
      (order, items) => order.Release(items), ct);
}
