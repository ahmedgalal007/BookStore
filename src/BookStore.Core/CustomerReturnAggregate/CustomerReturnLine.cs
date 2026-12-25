using BookStore.Core.BookAggregate;

namespace BookStore.Core.CustomerReturnAggregate;

public class CustomerReturnLine
{
  public BookId BookId { get; private set; }

  /// <summary>Copies that the customer asked to return.</summary>
  public int Quantity { get; private set; }
  public int RestockedQuantity { get; private set; }
  public int DamagedQuantity { get; private set; }

  /// <summary>What the customer gets back for the received copies before VAT, in the invoice's currency.</summary>
  public decimal Credit { get; private set; }

  /// <summary>The VAT that the customer gets back on top of <see cref="Credit"/>.</summary>
  public decimal CreditVat { get; private set; }

  /// <summary>Copies that came back and are credited, whether or not they can be sold again.</summary>
  public int ReceivedQuantity => RestockedQuantity + DamagedQuantity;

  private CustomerReturnLine() { }

  internal CustomerReturnLine(BookId bookId, int quantity)
  {
    BookId = bookId;
    Quantity = quantity;
  }

  internal void Receive(int restocked, int damaged, decimal credit, decimal creditVat)
  {
    RestockedQuantity = restocked;
    DamagedQuantity = damaged;
    Credit = credit;
    CreditVat = creditVat;
  }
}
