using BookStore.Core.BookAggregate;

namespace BookStore.Core.ShipmentAggregate;

public class ShipmentLine
{
  public BookId BookId { get; private set; }
  public int Quantity { get; private set; }

  private ShipmentLine() { }

  internal ShipmentLine(BookId bookId, int quantity)
  {
    BookId = bookId;
    Quantity = quantity;
  }
}
