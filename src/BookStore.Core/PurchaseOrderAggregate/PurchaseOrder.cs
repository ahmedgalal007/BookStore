using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.Core.PurchaseOrderAggregate;

/// <summary>
/// Copies that the distributor asks a publisher to deliver. It has no prices: the publisher gets a share of what is
/// sold, not money for what is delivered.
/// </summary>
public class PurchaseOrder : EntityBase<PurchaseOrder, PurchaseOrderId>, IAggregateRoot
{
  public const int NotesMaxLength = 1000;

  private readonly List<PurchaseOrderLine> _lines = [];

  public PublisherId PublisherId { get; private set; }
  public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;

  /// <summary>For the publisher: it is printed on the order.</summary>
  public string? Notes { get; private set; }
  public DateTime CreatedAtUtc { get; private set; }
  public DateTime? SentAtUtc { get; private set; }

  /// <summary>The day on which the publisher should deliver, if one was agreed.</summary>
  public DateOnly? ExpectedOn { get; private set; }
  public IReadOnlyList<PurchaseOrderLine> Lines => _lines;

  /// <summary>
  /// Changes with every update, so that two people can't receive the same delivery at once.
  /// </summary>
  public int Version { get; private set; }

  private PurchaseOrder() { }

  /// <param name="publisherId">The publisher of all the books.</param>
  /// <param name="items">The books, each of them once.</param>
  /// <param name="notes">Free text for the publisher.</param>
  /// <param name="nowUtc">The current time.</param>
  public PurchaseOrder(PublisherId publisherId, IReadOnlyCollection<BookQuantity> items, string? notes, DateTime nowUtc)
  {
    PublisherId = publisherId;
    CreatedAtUtc = nowUtc;
    SetContent(items, notes);
  }

  /// <summary>How many copies to order of a book, so that it has twice its low stock level again.</summary>
  /// <param name="lowStockLevel">Null for a book that nobody watches, which is never ordered by itself.</param>
  /// <param name="available">Copies that can still be sold.</param>
  /// <param name="onOrder">Copies that are already on their way.</param>
  public static int SuggestQuantity(int? lowStockLevel, int available, int onOrder)
  {
    var expected = (long)available + onOrder;
    if (lowStockLevel is not { } level || expected > level) return 0;

    return (int)Math.Clamp(2L * level - expected, 1, int.MaxValue);
  }

  /// <summary>Replaces the books and notes of a draft.</summary>
  public Result Change(IReadOnlyCollection<BookQuantity> items, string? notes)
  {
    if (Status != PurchaseOrderStatus.Draft) return WrongStatus("changed");

    SetContent(items, notes);
    Version++;
    return Result.Success();
  }

  /// <summary>The publisher got the order, so its copies are on their way.</summary>
  public Result MarkSent(DateOnly? expectedOn, DateTime nowUtc)
  {
    if (Status != PurchaseOrderStatus.Draft) return WrongStatus("sent");

    Status = PurchaseOrderStatus.Sent;
    SentAtUtc = nowUtc;
    ExpectedOn = expectedOn;
    Version++;
    return Result.Success();
  }

  /// <summary>Records a delivery, which can be only a part of the order.</summary>
  public Result Receive(IReadOnlyCollection<BookQuantity> items)
  {
    if (!IsOnItsWay) return WrongStatus("received");

    foreach (var item in items)
    {
      Guard.Against.NegativeOrZero(item.Quantity);
      var line = _lines.SingleOrDefault(l => l.BookId == item.BookId);
      if (line is null || items.Count(i => i.BookId == item.BookId) > 1 || item.Quantity > line.QuantityToReceive)
      {
        return BusinessRule.Broken("purchase_order.too_many_copies",
          "The delivery has more copies than the order still waits for.");
      }
    }

    foreach (var item in items) _lines.Single(line => line.BookId == item.BookId).ReceivedQuantity += item.Quantity;

    Status = _lines.All(line => line.QuantityToReceive == 0)
      ? PurchaseOrderStatus.Received
      : PurchaseOrderStatus.PartiallyReceived;
    Version++;
    return Result.Success();
  }

  /// <summary>Stops waiting for the copies that haven't arrived. Those that did arrive stay in the stock.</summary>
  public Result Cancel()
  {
    if (Status != PurchaseOrderStatus.Draft && !IsOnItsWay) return WrongStatus("cancelled");

    Status = Status == PurchaseOrderStatus.PartiallyReceived
      ? PurchaseOrderStatus.Closed
      : PurchaseOrderStatus.Cancelled;
    Version++;
    return Result.Success();
  }

  private bool IsOnItsWay => Status == PurchaseOrderStatus.Sent || Status == PurchaseOrderStatus.PartiallyReceived;

  private void SetContent(IReadOnlyCollection<BookQuantity> items, string? notes)
  {
    Guard.Against.NullOrEmpty(items);
    Notes = string.IsNullOrWhiteSpace(notes) ? null : Guard.Against.StringTooLong(notes.Trim(), NotesMaxLength);

    // The lines of books that stay are kept, because the database can't have a book's old and new line at once.
    _lines.RemoveAll(line => items.All(item => item.BookId != line.BookId));
    foreach (var item in items)
    {
      Guard.Against.NegativeOrZero(item.Quantity);
      if (_lines.SingleOrDefault(line => line.BookId == item.BookId) is { } line) line.Quantity = item.Quantity;
      else _lines.Add(new PurchaseOrderLine(item.BookId, item.Quantity));
    }
  }

  private Result WrongStatus(string action) =>
    BusinessRule.Broken("purchase_order.wrong_status", $"A purchase order that is {Status.Name} can't be {action}.");
}
