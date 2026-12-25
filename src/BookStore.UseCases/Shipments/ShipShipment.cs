using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases.Shop.OrderEmails;

namespace BookStore.UseCases.Shipments;

/// <summary>Records that a parcel left with a carrier, and tells the customer.</summary>
public record ShipShipmentCommand(ShipmentId ShipmentId, string Carrier, string? TrackingNumber) : ICommand<Result>;

public class ShipShipmentHandler(IRepository<Shipment> shipments, IReadRepository<Order> orders,
  IOrderEmails emails, TimeProvider clock)
  : ICommandHandler<ShipShipmentCommand, Result>
{
  public async ValueTask<Result> Handle(ShipShipmentCommand command, CancellationToken ct) =>
    await ShipmentUpdate.ApplyAsync(command.ShipmentId, shipments, orders,
      shipment => shipment.Ship(command.Carrier, command.TrackingNumber, clock.GetUtcNow().UtcDateTime),
      (order, items) =>
      {
        order.MarkShipped(items);
        emails.AddShipped(order.Id, command.ShipmentId);
      }, ct);
}
