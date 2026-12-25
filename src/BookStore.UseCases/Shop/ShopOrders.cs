using BookStore.Core;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;

namespace BookStore.UseCases.Shop;

public record ShopOrderSummaryDto(int Id, string Number, string Status, DateTime CreatedAtUtc, string Currency,
  decimal Total);

/// <summary>An order as its customer sees it. Notes are left out, because staff can write them too.</summary>
/// <param name="CreditedAmount">The value of the books that the customer returned.</param>
/// <param name="RefundDue">What the customer gets back, because they returned books after paying.</param>
/// <param name="Balance">What is still to be paid. Null until staff confirm the order, which issues the invoice.</param>
/// <param name="ReceiptUrl">The official receipt on the tax authority's website, once it is accepted there.</param>
public record ShopOrderDto(
  int Id,
  string Number,
  string Status,
  DateTime CreatedAtUtc,
  string Currency,
  decimal DiscountPercent,
  decimal Subtotal,
  decimal ShippingFee,
  decimal Vat,
  decimal Total,
  string ShippingAddress,
  string? InvoiceNumber,
  decimal? PaidAmount,
  decimal? CreditedAmount,
  decimal? RefundDue,
  decimal? Balance,
  string? ReceiptUrl,
  IReadOnlyList<ShopOrderLineDto> Lines,
  IReadOnlyList<ShopShipmentDto> Shipments);

public record ShopOrderLineDto(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total);

public record ShopShipmentDto(string Number, string Status, string? Carrier, string? TrackingNumber,
  DateTime? ShippedAtUtc, DateTime? DeliveredAtUtc, IReadOnlyList<ShopShipmentLineDto> Lines);

public record ShopShipmentLineDto(string Title, int Quantity);

public record ListShopOrdersQuery(CustomerId CustomerId, int Page, int PerPage)
  : IQuery<Result<PagedResult<ShopOrderSummaryDto>>>;

public class ListShopOrdersHandler(IOrderQueryService queries)
  : IQueryHandler<ListShopOrdersQuery, Result<PagedResult<ShopOrderSummaryDto>>>
{
  public async ValueTask<Result<PagedResult<ShopOrderSummaryDto>>> Handle(ListShopOrdersQuery query,
    CancellationToken ct)
  {
    var orders = await queries.ListAsync(null, query.CustomerId, query.Page, query.PerPage, ct);
    return new PagedResult<ShopOrderSummaryDto>(
      orders.Items.Select(o => new ShopOrderSummaryDto(o.Id, o.Number, o.Status, o.CreatedAtUtc, o.Currency, o.Total))
        .ToList(),
      orders.Page, orders.PerPage, orders.TotalCount, orders.TotalPages);
  }
}

/// <summary>Not found when the order is another customer's.</summary>
public record GetShopOrderQuery(CustomerId CustomerId, OrderId OrderId) : IQuery<Result<ShopOrderDto>>;

public class GetShopOrderHandler(IOrderQueryService orders, IInvoiceQueryService invoices)
  : IQueryHandler<GetShopOrderQuery, Result<ShopOrderDto>>
{
  public async ValueTask<Result<ShopOrderDto>> Handle(GetShopOrderQuery query, CancellationToken ct)
  {
    var order = await orders.GetAsync(query.OrderId, ct);
    if (order is null || order.CustomerId != query.CustomerId.Value) return Result.NotFound();

    var invoice = order.InvoiceId is { } invoiceId ? await invoices.GetAsync(InvoiceId.From(invoiceId), ct) : null;

    return new ShopOrderDto(order.Id, order.Number, order.Status, order.CreatedAtUtc, order.Currency,
      order.DiscountPercent, order.Subtotal, order.ShippingFee, order.Vat, order.Total, order.ShippingAddress,
      invoice?.Number, invoice?.PaidAmount, invoice?.CreditedAmount, invoice?.RefundDue, invoice?.Balance,
      invoice?.ElectronicReceipt is { IsProduction: true } receipt ? receipt.PublicUrl : null,
      order.Lines.Select(l => new ShopOrderLineDto(l.BookId, l.Title, l.UnitPrice, l.Quantity, l.Total)).ToList(),
      order.Shipments.Select(s => new ShopShipmentDto(s.Number, s.Status, s.Carrier, s.TrackingNumber,
        s.ShippedAtUtc, s.DeliveredAtUtc,
        s.Lines.Select(l => new ShopShipmentLineDto(l.Title, l.Quantity)).ToList())).ToList());
  }
}

/// <summary>Customers can cancel by themselves until staff confirm the order. After that they ask the distributor.</summary>
public record CancelShopOrderCommand(CustomerId CustomerId, OrderId OrderId) : ICommand<Result>;

public class CancelShopOrderHandler(IReadRepository<Order> orders, IMediator mediator)
  : ICommandHandler<CancelShopOrderCommand, Result>
{
  public async ValueTask<Result> Handle(CancelShopOrderCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null || order.CustomerId != command.CustomerId) return Result.NotFound();

    if (order.Status != OrderStatus.Pending)
    {
      return BusinessRule.Broken("order.wrong_status", "Customers can only cancel an order that is Pending.");
    }

    return await mediator.Send(new CancelOrderCommand(command.OrderId), ct);
  }
}
