using BookStore.Core.BookAggregate;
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
}
