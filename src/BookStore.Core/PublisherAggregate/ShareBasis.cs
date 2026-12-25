namespace BookStore.Core.PublisherAggregate;

/// <summary>The price that a publisher's share is a percentage of.</summary>
public sealed class ShareBasis : SmartEnum<ShareBasis>
{
  /// <summary>What the customer is charged for the books, after the discount.</summary>
  public static readonly ShareBasis SalePrice = new(nameof(SalePrice), 1);

  /// <summary>The price before the customer's discount, so the distributor bears the discount.</summary>
  public static readonly ShareBasis CoverPrice = new(nameof(CoverPrice), 2);

  private ShareBasis(string name, int value) : base(name, value) { }
}
