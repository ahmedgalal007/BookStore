using BookStore.Core.BookAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Core.OrderAggregate;

/// <summary>One book in an order. The title and price are copies from the time of the order.</summary>
public class OrderLine
{
  public BookId BookId { get; private set; }
  public string Title { get; private set; } = null!;
  public decimal UnitPrice { get; private set; }
  public int Quantity { get; private set; }

  /// <summary>The line's price after the discount and before VAT.</summary>
  public decimal Total { get; private set; }
  public VatTreatment VatTreatment { get; private set; } = VatTreatment.NotCharged;
  public decimal VatRate { get; private set; }
  public decimal Vat { get; private set; }

  /// <summary>Copies that are in a shipment, whether or not it has left.</summary>
  public int AllocatedQuantity { get; private set; }
  public int ShippedQuantity { get; private set; }
  public int DeliveredQuantity { get; private set; }

  /// <summary>Delivered copies that are in a return, whether or not they have come back.</summary>
  public int QuantityInReturns { get; private set; }

  public int QuantityToAllocate => Quantity - AllocatedQuantity;
  public int QuantityToReturn => DeliveredQuantity - QuantityInReturns;

  private OrderLine() { }

  internal OrderLine(BookId bookId, string title, decimal unitPrice, int quantity, decimal total)
  {
    BookId = bookId;
    Title = title;
    UnitPrice = unitPrice;
    Quantity = quantity;
    Total = total;
  }

  internal void SetVat(VatTreatment treatment, decimal rate, decimal vat)
  {
    VatTreatment = treatment;
    VatRate = rate;
    Vat = vat;
  }

  internal void Allocate(int quantity) => AllocatedQuantity += quantity;
  internal void Release(int quantity) => AllocatedQuantity -= quantity;
  internal void Ship(int quantity) => ShippedQuantity += quantity;
  internal void Deliver(int quantity) => DeliveredQuantity += quantity;
  internal void PutInReturn(int quantity) => QuantityInReturns += quantity;
  internal void TakeOutOfReturn(int quantity) => QuantityInReturns -= quantity;
}
