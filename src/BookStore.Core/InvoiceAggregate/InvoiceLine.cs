using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Core.InvoiceAggregate;

public class InvoiceLine
{
  public BookId BookId { get; private set; }
  public string Title { get; private set; } = null!;
  public decimal UnitPrice { get; private set; }
  public int Quantity { get; private set; }

  /// <summary>After the discount and before VAT.</summary>
  public decimal Total { get; private set; }
  public VatTreatment VatTreatment { get; private set; } = VatTreatment.NotCharged;
  public decimal VatRate { get; private set; }
  public decimal Vat { get; private set; }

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
    VatTreatment = line.VatTreatment;
    VatRate = line.VatRate;
    Vat = line.Vat;
  }

  /// <summary>
  /// Credits copies at the price they were sold for, and returns the amount before VAT and its VAT. Each credit is
  /// the difference between two rounded totals, so crediting all copies in parts adds up to exactly the line's amounts.
  /// </summary>
  internal (decimal Credit, decimal Vat) Credit(int quantity, Currency currency)
  {
    var before = CreditedQuantity;
    CreditedQuantity += Guard.Against.OutOfRange(quantity, nameof(quantity), 0, Quantity - CreditedQuantity);
    return (Share(Total), Share(Vat));

    decimal Share(decimal amount) =>
      currency.Round(amount * CreditedQuantity / Quantity) - currency.Round(amount * before / Quantity);
  }
}
