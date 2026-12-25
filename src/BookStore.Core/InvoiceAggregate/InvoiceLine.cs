using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.Core.InvoiceAggregate;

public class InvoiceLine
{
  public BookId BookId { get; private set; }
  public string Title { get; private set; } = null!;
  public decimal UnitPrice { get; private set; }
  public int Quantity { get; private set; }
  public decimal Total { get; private set; }

  /// <summary>Copies that came back and were credited.</summary>
  public int CreditedQuantity { get; private set; }

  private InvoiceLine() { }

  internal InvoiceLine(OrderLine line)
  {
    BookId = line.BookId;
    Title = line.Title;
    UnitPrice = line.UnitPrice;
    Quantity = line.Quantity;
    Total = line.Total;
  }

  /// <summary>
  /// Credits copies at the price they were sold for, and returns the amount. Each credit is the difference
  /// between two rounded totals, so crediting all copies in parts adds up to exactly the line's total.
  /// </summary>
  internal decimal Credit(int quantity, Currency currency)
  {
    var before = AmountFor(CreditedQuantity, currency);
    CreditedQuantity += Guard.Against.OutOfRange(quantity, nameof(quantity), 0, Quantity - CreditedQuantity);
    return AmountFor(CreditedQuantity, currency) - before;
  }

  private decimal AmountFor(int copies, Currency currency) => currency.Round(Total * copies / Quantity);
}
