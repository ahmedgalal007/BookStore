namespace BookStore.Core.CustomerReturnAggregate;

public sealed class ReturnStatus : SmartEnum<ReturnStatus>
{
  /// <summary>Agreed with the customer. The books haven't come back yet, so nothing is credited.</summary>
  public static readonly ReturnStatus Requested = new(nameof(Requested), 1);

  /// <summary>The books came back: the stock and the invoice are updated.</summary>
  public static readonly ReturnStatus Received = new(nameof(Received), 2);
  public static readonly ReturnStatus Cancelled = new(nameof(Cancelled), 3);

  private ReturnStatus(string name, int value) : base(name, value) { }
}
