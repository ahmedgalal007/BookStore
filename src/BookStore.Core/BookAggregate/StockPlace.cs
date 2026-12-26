namespace BookStore.Core.BookAggregate;

/// <summary>Where copies of a book are.</summary>
public sealed class StockPlace : SmartEnum<StockPlace>
{
  /// <summary>The distributor's own warehouse.</summary>
  public static readonly StockPlace Warehouse = new(nameof(Warehouse), 1);

  /// <summary>Still at the book's publisher.</summary>
  public static readonly StockPlace Publisher = new(nameof(Publisher), 2);

  private StockPlace(string name, int value) : base(name, value) { }
}
