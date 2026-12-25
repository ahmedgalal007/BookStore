namespace BookStore.UseCases.Shipments;

public record ShipmentDto(
  int Id,
  string Number,
  int OrderId,
  string OrderNumber,
  string CustomerName,
  string ShippingAddress,
  string Status,
  string? Carrier,
  string? TrackingNumber,
  DateTime CreatedAtUtc,
  DateTime? ShippedAtUtc,
  DateTime? DeliveredAtUtc,
  IReadOnlyList<ShipmentLineDto> Lines);

public record ShipmentLineDto(int BookId, string Title, int Quantity);
