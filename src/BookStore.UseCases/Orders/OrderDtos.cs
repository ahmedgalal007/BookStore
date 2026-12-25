using BookStore.UseCases.Returns;
using BookStore.UseCases.Shipments;

namespace BookStore.UseCases.Orders;

public record OrderSummaryDto(
  int Id,
  string Number,
  int CustomerId,
  string CustomerName,
  string Status,
  DateTime CreatedAtUtc,
  string Currency,
  decimal Total);

public record OrderDto(
  int Id,
  string Number,
  int CustomerId,
  string CustomerName,
  string? CustomerPhone,
  string Status,
  DateTime CreatedAtUtc,
  string Currency,
  decimal ExchangeRate,
  decimal DiscountPercent,
  decimal Subtotal,
  decimal ShippingFee,
  decimal Vat,
  decimal Total,
  string ShippingAddress,
  string? Notes,
  int? InvoiceId,
  IReadOnlyList<OrderLineDto> Lines,
  IReadOnlyList<ShipmentDto> Shipments,
  IReadOnlyList<ReturnDto> Returns);

public record OrderLineDto(
  int BookId,
  string Title,
  decimal UnitPrice,
  int Quantity,
  decimal Total,
  decimal Vat,
  int AllocatedQuantity,
  int ShippedQuantity,
  int DeliveredQuantity,
  int QuantityInReturns);
