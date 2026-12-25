using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Orders;

namespace BookStore.Infrastructure.Data.Queries;

public class OrderQueryService(AppDbContext db, ITaxAuthority taxAuthority,
  IReceiptAuthority receiptAuthority) : IOrderQueryService
{
  public Task<UseCases.PagedResult<OrderSummaryDto>> ListAsync(OrderStatus? status, CustomerId? customerId, int page,
    int perPage, CancellationToken ct)
  {
    var orders = db.Orders.AsNoTracking();
    if (status is not null) orders = orders.Where(o => o.Status == status);
    if (customerId is { } id) orders = orders.Where(o => o.CustomerId == id);

    return orders
      .OrderByDescending(o => o.Id)
      .Select(o => new OrderSummaryDto(
        o.Id.Value,
        DocumentNumber.ForOrder(o.Id.Value),
        o.CustomerId.Value,
        db.Customers.Where(c => c.Id == o.CustomerId).Select(c => c.Name).Single(),
        o.Status.Name,
        o.CreatedAtUtc,
        o.Currency.Name,
        o.Lines.Sum(l => l.Total + l.Vat) + o.ShippingFee + o.ShippingVat))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<OrderDto?> GetAsync(OrderId orderId, CancellationToken ct)
  {
    var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId, ct);
    if (order is null) return null;

    var customer = await db.Customers.Where(c => c.Id == order.CustomerId).Select(c => new { c.Name, c.Phone })
      .SingleAsync(ct);
    var invoiceId = await db.Invoices.Where(i => i.OrderId == orderId).Select(i => (int?)i.Id.Value)
      .SingleOrDefaultAsync(ct);
    var shipments = await db.Shipments.AsNoTracking().Where(s => s.OrderId == orderId)
      .OrderBy(s => s.Id).ToListAsync(ct);
    var returns = await db.CustomerReturns.AsNoTracking().Where(r => r.OrderId == orderId)
      .OrderBy(r => r.Id).ToListAsync(ct);
    var documents = await ReturnDocuments.LoadAsync(db, taxAuthority, receiptAuthority, returns, ct);

    return new OrderDto(
      order.Id.Value,
      DocumentNumber.ForOrder(order.Id.Value),
      order.CustomerId.Value,
      customer.Name,
      customer.Phone,
      order.Status.Name,
      order.CreatedAtUtc,
      order.Currency.Name,
      order.ExchangeRate,
      order.DiscountPercent,
      order.Subtotal,
      order.ShippingFee,
      order.Vat,
      order.Total,
      order.ShippingAddress,
      order.Notes,
      invoiceId,
      order.Lines.Select(l => new OrderLineDto(l.BookId.Value, l.Title, l.UnitPrice, l.Quantity, l.Total,
        l.Vat, l.AllocatedQuantity, l.ShippedQuantity, l.DeliveredQuantity, l.QuantityInReturns)).ToList(),
      shipments.Select(s => ShipmentQueryService.ToDto(s, order, customer.Name)).ToList(),
      returns.Select(r => ReturnQueryService.ToDto(r, order, customer.Name, documents)).ToList());
  }

  public async Task<OrderId?> FindByCheckoutAsync(CustomerId customerId, Guid checkoutId, CancellationToken ct)
  {
    var order = await db.Orders.AsNoTracking()
      .SingleOrDefaultAsync(o => o.CheckoutId == checkoutId && o.CustomerId == customerId, ct);
    return order?.Id;
  }
}
