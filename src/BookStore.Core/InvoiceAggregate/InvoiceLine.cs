using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.Core.InvoiceAggregate;

public class InvoiceLine
{
  public BookId BookId { get; private set; }
  public string Title { get; private set; } = null!;
  public decimal UnitPrice { get; private set; }
  public int Quantity { get; private set; }
  public decimal Total { get; private set; }

  private InvoiceLine() { }

  internal InvoiceLine(OrderLine line)
  {
    BookId = line.BookId;
    Title = line.Title;
    UnitPrice = line.UnitPrice;
    Quantity = line.Quantity;
    Total = line.Total;
  }
}
