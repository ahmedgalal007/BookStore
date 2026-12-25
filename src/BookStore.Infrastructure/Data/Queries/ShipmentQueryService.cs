using BookStore.Core.OrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Shipments;

namespace BookStore.Infrastructure.Data.Queries;

public class ShipmentQueryService(AppDbContext db) : IShipmentQueryService
{
  public async Task<UseCases.PagedResult<ShipmentDto>> ListAsync(ShipmentStatus? status, int page, int perPage,
    CancellationToken ct)
  {
    var shipments = db.Shipments.AsNoTracking();
    if (status is not null) shipments = shipments.Where(s => s.Status == status);

    var result = await shipments.OrderByDescending(s => s.Id).ToPagedResultAsync(page, perPage, ct);

    var orderIds = result.Items.Select(s => s.OrderId).Distinct().ToList();
    var orders = await db.Orders.AsNoTracking().Where(o => orderIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
    var customerIds = orders.Values.Select(o => o.CustomerId).Distinct().ToList();
    var customerNames = await db.Customers.Where(c => customerIds.Contains(c.Id))
      .Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name, ct);

    var items = result.Items.Select(shipment =>
    {
      var order = orders[shipment.OrderId];
      return ToDto(shipment, order, customerNames[order.CustomerId]);
    }).ToList();

    return new(items, result.Page, result.PerPage, result.TotalCount, result.TotalPages);
  }

  internal static ShipmentDto ToDto(Shipment shipment, Order order, string customerName) =>
    new(
      shipment.Id.Value,
      DocumentNumber.ForShipment(shipment.Id.Value),
      order.Id.Value,
      DocumentNumber.ForOrder(order.Id.Value),
      customerName,
      order.ShippingAddress,
      shipment.Status.Name,
      shipment.Carrier,
      shipment.TrackingNumber,
      shipment.CreatedAtUtc,
      shipment.ShippedAtUtc,
      shipment.DeliveredAtUtc,
      shipment.Lines.Select(line => new ShipmentLineDto(line.BookId.Value,
        order.Lines.Single(l => l.BookId == line.BookId).Title, line.Quantity)).ToList());
}
