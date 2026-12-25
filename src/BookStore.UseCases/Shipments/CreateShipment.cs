using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;

namespace BookStore.UseCases.Shipments;

/// <summary>Starts preparing a parcel for a confirmed order.</summary>
/// <param name="OrderId">The order.</param>
/// <param name="Items">The books in the parcel, or empty for everything the order still needs.</param>
public record CreateShipmentCommand(OrderId OrderId, IReadOnlyList<BookQuantity> Items) : ICommand<Result<ShipmentId>>;

public class CreateShipmentHandler(IReadRepository<Order> orders, IRepository<Shipment> shipments, TimeProvider clock)
  : ICommandHandler<CreateShipmentCommand, Result<ShipmentId>>
{
  public async ValueTask<Result<ShipmentId>> Handle(CreateShipmentCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null) return Result.NotFound();

    var items = command.Items.Count > 0
      ? command.Items
      : order.Lines.Where(line => line.QuantityToAllocate > 0)
        .Select(line => new BookQuantity(line.BookId, line.QuantityToAllocate))
        .ToList();

    var allocated = order.Allocate(items);
    if (!allocated.IsSuccess) return allocated;

    // Saves the order and the shipment together: the repositories share one database context.
    var shipment = await shipments.AddAsync(new Shipment(order.Id, items, clock.GetUtcNow().UtcDateTime), ct);
    return shipment.Id;
  }
}
