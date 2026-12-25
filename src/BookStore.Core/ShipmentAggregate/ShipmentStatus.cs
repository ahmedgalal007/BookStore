namespace BookStore.Core.ShipmentAggregate;

public sealed class ShipmentStatus : SmartEnum<ShipmentStatus>
{
  public static readonly ShipmentStatus Preparing = new(nameof(Preparing), 1);
  public static readonly ShipmentStatus Shipped = new(nameof(Shipped), 2);
  public static readonly ShipmentStatus Delivered = new(nameof(Delivered), 3);
  public static readonly ShipmentStatus Cancelled = new(nameof(Cancelled), 4);

  private ShipmentStatus(string name, int value) : base(name, value) { }
}
