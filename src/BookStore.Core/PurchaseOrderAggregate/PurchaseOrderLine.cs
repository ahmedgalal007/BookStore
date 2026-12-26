using BookStore.Core.BookAggregate;

namespace BookStore.Core.PurchaseOrderAggregate;

public class PurchaseOrderLine
{
  public BookId BookId { get; private set; }
  public int Quantity { get; internal set; }

  /// <summary>Copies that arrived so far.</summary>
  public int ReceivedQuantity { get; internal set; }
  public int QuantityToReceive => Quantity - ReceivedQuantity;

  private PurchaseOrderLine() { }

  internal PurchaseOrderLine(BookId bookId, int quantity)
  {
    BookId = bookId;
    Quantity = quantity;
  }
}
