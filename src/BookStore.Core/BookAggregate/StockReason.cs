namespace BookStore.Core.BookAggregate;

/// <summary>Why the number of copies changed.</summary>
public sealed class StockReason : SmartEnum<StockReason>
{
  /// <summary>What the book started with.</summary>
  public static readonly StockReason Opening = new(nameof(Opening), 1);
  public static readonly StockReason OrderConfirmed = new(nameof(OrderConfirmed), 2);
  public static readonly StockReason OrderCancelled = new(nameof(OrderCancelled), 3);
  public static readonly StockReason CustomerReturn = new(nameof(CustomerReturn), 4);
  public static readonly StockReason ReceivedFromPublisher = new(nameof(ReceivedFromPublisher), 5);
  public static readonly StockReason ReturnedToPublisher = new(nameof(ReturnedToPublisher), 6);

  /// <summary>Someone counted the warehouse.</summary>
  public static readonly StockReason Count = new(nameof(Count), 7);
  public static readonly StockReason Damaged = new(nameof(Damaged), 8);
  public static readonly StockReason Lost = new(nameof(Lost), 9);
  public static readonly StockReason Correction = new(nameof(Correction), 10);

  /// <summary>The publisher told how many copies it has.</summary>
  public static readonly StockReason PublisherReport = new(nameof(PublisherReport), 11);

  /// <summary>Those that a person can choose for an adjustment. The others belong to an action of their own.</summary>
  public static readonly IReadOnlyList<StockReason> ForAdjustments = [Damaged, Lost, Correction];

  private StockReason(string name, int value) : base(name, value) { }
}
