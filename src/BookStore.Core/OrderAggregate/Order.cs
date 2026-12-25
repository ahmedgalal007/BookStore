using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Core.OrderAggregate;

public class Order : EntityBase<Order, OrderId>, IAggregateRoot
{
  public const int NotesMaxLength = 1000;

  private readonly List<OrderLine> _lines = [];

  public CustomerId CustomerId { get; private set; }
  public OrderStatus Status { get; private set; } = OrderStatus.Pending;
  public DateTime CreatedAtUtc { get; private set; }
  public Currency Currency { get; private set; } = null!;

  /// <summary>EGP per unit of the order's currency when the order was created.</summary>
  public decimal ExchangeRate { get; private set; }
  public decimal DiscountPercent { get; private set; }
  public decimal ShippingFee { get; private set; }
  public VatTreatment ShippingVatTreatment { get; private set; } = VatTreatment.NotCharged;
  public decimal ShippingVatRate { get; private set; }
  public decimal ShippingVat { get; private set; }
  public string ShippingAddress { get; private set; } = null!;
  public string? Notes { get; private set; }

  /// <summary>
  /// Identifies the checkout on the storefront that placed the order, so that sending it twice makes one order.
  /// Null for orders that staff entered.
  /// </summary>
  public Guid? CheckoutId { get; private set; }
  public IReadOnlyList<OrderLine> Lines => _lines;

  /// <summary>
  /// Changes with every update, so that two people working on the same order can't overwrite each other.
  /// </summary>
  public int Version { get; private set; }

  public decimal Subtotal => _lines.Sum(line => line.Total);

  /// <summary>On the books and the shipping. It is added to the prices, which don't include it.</summary>
  public decimal Vat => _lines.Sum(line => line.Vat) + ShippingVat;
  public decimal Total => Subtotal + ShippingFee + Vat;

  private Order() { }

  public Order(CustomerId customerId, Currency currency, decimal exchangeRate, decimal discountPercent,
    decimal shippingFee, string shippingAddress, string? notes, DateTime nowUtc,
    Guid? checkoutId = null)
  {
    CustomerId = customerId;
    Currency = currency;
    ExchangeRate = Guard.Against.NegativeOrZero(exchangeRate);
    DiscountPercent = Guard.Against.OutOfRange(discountPercent, nameof(discountPercent), 0, 100);
    ShippingFee = currency.Round(Guard.Against.Negative(shippingFee));
    ShippingAddress = Guard.Against.StringTooLong(
      Guard.Against.NullOrWhiteSpace(shippingAddress).Trim(), Customer.AddressMaxLength);
    Notes = string.IsNullOrWhiteSpace(notes) ? null : Guard.Against.StringTooLong(notes.Trim(), NotesMaxLength);
    CreatedAtUtc = nowUtc;
    CheckoutId = checkoutId;
  }

  /// <param name="book">The book to add. Each book has one line.</param>
  /// <param name="unitPrice">The book's price in the order's currency, before the discount.</param>
  /// <param name="quantity">The number of copies.</param>
  public Result AddLine(Book book, decimal unitPrice, int quantity)
  {
    Guard.Against.Negative(unitPrice);
    Guard.Against.NegativeOrZero(quantity);

    if (Status != OrderStatus.Pending) return WrongStatus("changed");

    if (!book.IsActive)
    {
      return BusinessRule.Broken("order.book_not_sold", $"\"{book.Title}\" is no longer sold.");
    }

    if (_lines.Any(line => line.BookId == book.Id))
    {
      return BusinessRule.Broken("order.duplicate_book", $"\"{book.Title}\" is in the order twice.");
    }

    var total = GetLineTotal(Currency, unitPrice, quantity, DiscountPercent);
    _lines.Add(new OrderLine(book.Id, book.Title, unitPrice, quantity, total));
    Version++;
    return Result.Success();
  }

  /// <summary>The price of the copies after the discount. The storefront's cart shows it before there is an order.</summary>
  public static decimal GetLineTotal(Currency currency, decimal unitPrice, int quantity, decimal discountPercent) =>
    currency.Round(unitPrice * quantity * (1 - discountPercent / 100));

  public static decimal GetVat(Currency currency, decimal amount, decimal rate) => currency.Round(amount * rate / 100);

  /// <summary>
  /// Works out the VAT of every line and of the shipping. Call it after the lines are added, and again just
  /// before confirming, because the invoice needs the rules of its own day.
  /// </summary>
  /// <param name="rules">How to tax this customer.</param>
  /// <param name="books">Every book in the order.</param>
  public Result ApplyVat(VatRules rules, IEnumerable<Book> books)
  {
    if (Status != OrderStatus.Pending) return WrongStatus("changed");

    var vatableIds = books.Where(book => book.IsVatable).Select(book => book.Id).ToHashSet();
    foreach (var line in _lines)
    {
      var (treatment, rate) = rules.For(vatableIds.Contains(line.BookId));
      line.SetVat(treatment, rate, GetVat(Currency, line.Total, rate));
    }

    (ShippingVatTreatment, ShippingVatRate) = rules.For(rules.IsShippingVatable);
    ShippingVat = GetVat(Currency, ShippingFee, ShippingVatRate);
    Version++;
    return Result.Success();
  }

  public Result Confirm()
  {
    if (Status != OrderStatus.Pending) return WrongStatus("confirmed");
    if (_lines.Count == 0) return BusinessRule.Broken("order.empty", "The order has no books.");

    Status = OrderStatus.Confirmed;
    Version++;
    return Result.Success();
  }

  public Result Cancel()
  {
    if (Status != OrderStatus.Pending && Status != OrderStatus.Confirmed) return WrongStatus("cancelled");

    if (_lines.Any(line => line.AllocatedQuantity > 0))
    {
      return BusinessRule.Broken("order.has_shipments", "Cancel the order's shipments first.");
    }

    Status = OrderStatus.Cancelled;
    Version++;
    return Result.Success();
  }

  /// <summary>Puts copies aside for a shipment.</summary>
  public Result Allocate(IReadOnlyCollection<BookQuantity> items)
  {
    if (Status != OrderStatus.Confirmed && Status != OrderStatus.PartiallyShipped) return WrongStatus("shipped");
    if (items.Count == 0) return BusinessRule.Broken("shipment.empty", "The shipment has no books.");

    foreach (var item in items)
    {
      Guard.Against.NegativeOrZero(item.Quantity);
      var line = _lines.SingleOrDefault(l => l.BookId == item.BookId);
      if (line is null || items.Count(i => i.BookId == item.BookId) > 1 || item.Quantity > line.QuantityToAllocate)
      {
        return BusinessRule.Broken("shipment.too_many_copies",
          "The shipment has more copies than the order still needs.");
      }
    }

    ForEachLine(items, (line, quantity) => line.Allocate(quantity));
    return Result.Success();
  }

  /// <summary>Takes back copies from a shipment that was cancelled before it left.</summary>
  public void Release(IEnumerable<BookQuantity> items) =>
    ForEachLine(items, (line, quantity) => line.Release(quantity));

  public void MarkShipped(IEnumerable<BookQuantity> items) =>
    ForEachLine(items, (line, quantity) => line.Ship(quantity));

  public void MarkDelivered(IEnumerable<BookQuantity> items) =>
    ForEachLine(items, (line, quantity) => line.Deliver(quantity));

  /// <summary>Puts delivered copies aside for a return, so that nobody can return them twice.</summary>
  public Result PutInReturn(IReadOnlyCollection<BookQuantity> items)
  {
    if (items.Count == 0) return BusinessRule.Broken("return.empty", "The return has no books.");

    foreach (var item in items)
    {
      Guard.Against.NegativeOrZero(item.Quantity);
      var line = _lines.SingleOrDefault(l => l.BookId == item.BookId);
      if (line is null || items.Count(i => i.BookId == item.BookId) > 1 || item.Quantity > line.QuantityToReturn)
      {
        return BusinessRule.Broken("return.not_delivered",
          "The return has more copies than were delivered and not yet returned.");
      }
    }

    ForEachLine(items, (line, quantity) => line.PutInReturn(quantity));
    return Result.Success();
  }

  /// <summary>Takes back copies that didn't come back with a return, so the customer can still return them.</summary>
  public void TakeOutOfReturn(IEnumerable<BookQuantity> items) =>
    ForEachLine(items, (line, quantity) => line.TakeOutOfReturn(quantity));

  private void ForEachLine(IEnumerable<BookQuantity> items, Action<OrderLine, int> change)
  {
    foreach (var item in items)
    {
      change(_lines.Single(line => line.BookId == item.BookId), item.Quantity);
    }

    Status = _lines.All(line => line.DeliveredQuantity == line.Quantity) ? OrderStatus.Delivered
      : _lines.All(line => line.ShippedQuantity == line.Quantity) ? OrderStatus.Shipped
      : _lines.Any(line => line.ShippedQuantity > 0) ? OrderStatus.PartiallyShipped
      : OrderStatus.Confirmed;
    Version++;
  }

  private Result WrongStatus(string action) =>
    BusinessRule.Broken("order.wrong_status", $"An order that is {Status.Name} can't be {action}.");
}
