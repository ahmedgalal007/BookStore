using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

/// <summary>Records that a parcel left with a carrier.</summary>
public record ShipShipmentCommand(ShipmentId ShipmentId, string Carrier, string? TrackingNumber) : ICommand<Result>;

public class ShipShipmentHandler(IRepository<Shipment> shipments, IReadRepository<Order> orders, TimeProvider clock)
  : ICommandHandler<ShipShipmentCommand, Result>
{
  public async ValueTask<Result> Handle(ShipShipmentCommand command, CancellationToken ct) =>
    await ShipmentUpdate.ApplyAsync(command.ShipmentId, shipments, orders,
      shipment => shipment.Ship(command.Carrier, command.TrackingNumber, clock.GetUtcNow().UtcDateTime),
      (order, items) => order.MarkShipped(items), ct);
}
