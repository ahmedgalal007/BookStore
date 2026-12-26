namespace BookStore.Core.PurchaseOrderAggregate;

public sealed class PurchaseOrderStatus : SmartEnum<PurchaseOrderStatus>
{
  /// <summary>Still being put together. The publisher doesn't know about it.</summary>
  public static readonly PurchaseOrderStatus Draft = new(nameof(Draft), 1);

  /// <summary>The publisher has it, and nothing has arrived yet.</summary>
  public static readonly PurchaseOrderStatus Sent = new(nameof(Sent), 2);
  public static readonly PurchaseOrderStatus PartiallyReceived = new(nameof(PartiallyReceived), 3);

  /// <summary>Every copy arrived.</summary>
  public static readonly PurchaseOrderStatus Received = new(nameof(Received), 4);

  /// <summary>Some copies arrived, and nobody waits for the others anymore.</summary>
  public static readonly PurchaseOrderStatus Closed = new(nameof(Closed), 5);

  /// <summary>Dropped before anything arrived.</summary>
  public static readonly PurchaseOrderStatus Cancelled = new(nameof(Cancelled), 6);

  private PurchaseOrderStatus(string name, int value) : base(name, value) { }
}
