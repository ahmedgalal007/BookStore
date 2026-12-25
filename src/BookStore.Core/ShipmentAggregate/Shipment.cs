using BookStore.Core.OrderAggregate;

namespace BookStore.Core.ShipmentAggregate;

/// <summary>A parcel with all or some of an order's books. An order can have several.</summary>
public class Shipment : EntityBase<Shipment, ShipmentId>, IAggregateRoot
{
  public const int CarrierMaxLength = 100;
  public const int TrackingNumberMaxLength = 100;

  private readonly List<ShipmentLine> _lines = [];

  public OrderId OrderId { get; private set; }
  public ShipmentStatus Status { get; private set; } = ShipmentStatus.Preparing;
  public string? Carrier { get; private set; }
  public string? TrackingNumber { get; private set; }
  public DateTime CreatedAtUtc { get; private set; }
  public DateTime? ShippedAtUtc { get; private set; }
  public DateTime? DeliveredAtUtc { get; private set; }
  public IReadOnlyList<ShipmentLine> Lines => _lines;

  private Shipment() { }

  /// <param name="orderId">The order, which must already have allocated the items.</param>
  /// <param name="items">The books in the parcel.</param>
  /// <param name="nowUtc">The current time.</param>
  public Shipment(OrderId orderId, IEnumerable<BookQuantity> items, DateTime nowUtc)
  {
    OrderId = orderId;
    CreatedAtUtc = nowUtc;
    _lines.AddRange(items.Select(item => new ShipmentLine(item.BookId, item.Quantity)));
  }

  public IReadOnlyList<BookQuantity> GetItems() =>
    _lines.Select(line => new BookQuantity(line.BookId, line.Quantity)).ToList();

  public Result Ship(string carrier, string? trackingNumber, DateTime nowUtc)
  {
    if (Status != ShipmentStatus.Preparing) return WrongStatus("shipped");

    Carrier = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(carrier).Trim(), CarrierMaxLength);
    TrackingNumber = string.IsNullOrWhiteSpace(trackingNumber)
      ? null
      : Guard.Against.StringTooLong(trackingNumber.Trim(), TrackingNumberMaxLength);
    ShippedAtUtc = nowUtc;
    Status = ShipmentStatus.Shipped;
    return Result.Success();
  }

  public Result Deliver(DateTime nowUtc)
  {
    if (Status != ShipmentStatus.Shipped) return WrongStatus("delivered");

    DeliveredAtUtc = nowUtc;
    Status = ShipmentStatus.Delivered;
    return Result.Success();
  }

  public Result Cancel()
  {
    if (Status != ShipmentStatus.Preparing) return WrongStatus("cancelled");

    Status = ShipmentStatus.Cancelled;
    return Result.Success();
  }

  private Result WrongStatus(string action) =>
    BusinessRule.Broken("shipment.wrong_status", $"A shipment that is {Status.Name} can't be {action}.");
}
