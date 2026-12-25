using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

/// <summary>Records that the customer received a parcel.</summary>
public record DeliverShipmentCommand(ShipmentId ShipmentId) : ICommand<Result>;

public class DeliverShipmentHandler(IRepository<Shipment> shipments, IReadRepository<Order> orders, TimeProvider clock)
  : ICommandHandler<DeliverShipmentCommand, Result>
{
  public async ValueTask<Result> Handle(DeliverShipmentCommand command, CancellationToken ct) =>
    await ShipmentUpdate.ApplyAsync(command.ShipmentId, shipments, orders,
      shipment => shipment.Deliver(clock.GetUtcNow().UtcDateTime),
      (order, items) => order.MarkDelivered(items), ct);
}
