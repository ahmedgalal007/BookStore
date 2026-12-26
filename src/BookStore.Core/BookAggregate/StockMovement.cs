using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.Core.BookAggregate;

/// <summary>One change to the number of copies of a book. Only the book adds them, and they never change.</summary>
public class StockMovement
{
  public const int NoteMaxLength = 200;

  public long Id { get; private set; }
  public BookId BookId { get; private set; }
  public StockPlace Place { get; private set; } = null!;
  public StockReason Reason { get; private set; } = null!;
  public int Change { get; private set; }

  /// <summary>The copies at the place after the change. For the warehouse, those that can still be sold.</summary>
  public int Balance { get; private set; }
  public DateTime OccurredAtUtc { get; private set; }
  public OrderId? OrderId { get; private set; }

  /// <summary>The order that the copies were delivered for, if there was one.</summary>
  public PurchaseOrderId? PurchaseOrderId { get; private set; }

  /// <summary>Such as the number of the publisher's delivery note.</summary>
  public string? Note { get; private set; }

  private StockMovement() { }

  internal StockMovement(StockPlace place, StockReason reason, int change, int balance, DateTime nowUtc,
    OrderId? orderId, PurchaseOrderId? purchaseOrderId, string? note)
  {
    Place = place;
    Reason = reason;
    Change = change;
    Balance = balance;
    OccurredAtUtc = nowUtc;
    OrderId = orderId;
    PurchaseOrderId = purchaseOrderId;
    Note = string.IsNullOrWhiteSpace(note) ? null : Guard.Against.StringTooLong(note.Trim(), NoteMaxLength);
  }
}
