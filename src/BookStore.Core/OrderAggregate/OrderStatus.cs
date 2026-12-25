namespace BookStore.Core.OrderAggregate;

public sealed class OrderStatus : SmartEnum<OrderStatus>
{
  /// <summary>Waiting for the distributor. Nothing is taken from the stock yet.</summary>
  public static readonly OrderStatus Pending = new(nameof(Pending), 1);

  /// <summary>Accepted: the copies are reserved and the invoice is issued.</summary>
  public static readonly OrderStatus Confirmed = new(nameof(Confirmed), 2);
  public static readonly OrderStatus PartiallyShipped = new(nameof(PartiallyShipped), 3);
  public static readonly OrderStatus Shipped = new(nameof(Shipped), 4);
  public static readonly OrderStatus Delivered = new(nameof(Delivered), 5);
  public static readonly OrderStatus Cancelled = new(nameof(Cancelled), 6);

  private OrderStatus(string name, int value) : base(name, value) { }
}
