using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Core.InvoiceAggregate;

/// <summary>The sale of one confirmed order, and the payments received for it.</summary>
public class Invoice : EntityBase<Invoice, InvoiceId>, IAggregateRoot
{
  private readonly List<InvoiceLine> _lines = [];
  private readonly List<Payment> _payments = [];

  public OrderId OrderId { get; private set; }
  public CustomerId CustomerId { get; private set; }
  public InvoiceStatus Status { get; private set; } = InvoiceStatus.Unpaid;
  public DateTime IssuedAtUtc { get; private set; }
  public Currency Currency { get; private set; } = null!;
  public decimal ExchangeRate { get; private set; }
  public decimal DiscountPercent { get; private set; }
  public decimal ShippingFee { get; private set; }
  public VatTreatment ShippingVatTreatment { get; private set; } = VatTreatment.NotCharged;
  public decimal ShippingVatRate { get; private set; }
  public decimal ShippingVat { get; private set; }

  /// <summary>On the books and the shipping. The total includes it.</summary>
  public decimal Vat { get; private set; }
  public decimal Total { get; private set; }
  public decimal PaidAmount { get; private set; }

  /// <summary>The value of returned books, with VAT. The total stays as it was issued.</summary>
  public decimal CreditedAmount { get; private set; }

  /// <summary>See <see cref="Order.Version"/>.</summary>
  public int Version { get; private set; }
  public IReadOnlyList<InvoiceLine> Lines => _lines;
  public IReadOnlyList<Payment> Payments => _payments;

  /// <summary>What the customer still owes.</summary>
  public decimal Balance => Status == InvoiceStatus.Void ? 0 : Math.Max(0, Total - CreditedAmount - PaidAmount);

  /// <summary>What the customer paid too much, because they returned books after paying.</summary>
  public decimal RefundDue => Status == InvoiceStatus.Void ? 0 : Math.Max(0, PaidAmount + CreditedAmount - Total);

  private Invoice() { }

  public Invoice(Order order, DateTime nowUtc)
  {
    if (order.Status != OrderStatus.Confirmed)
    {
      throw new ArgumentException("Only a confirmed order can be invoiced.", nameof(order));
    }

    OrderId = order.Id;
    CustomerId = order.CustomerId;
    IssuedAtUtc = nowUtc;
    Currency = order.Currency;
    ExchangeRate = order.ExchangeRate;
    DiscountPercent = order.DiscountPercent;
    ShippingFee = order.ShippingFee;
    ShippingVatTreatment = order.ShippingVatTreatment;
    ShippingVatRate = order.ShippingVatRate;
    ShippingVat = order.ShippingVat;
    Vat = order.Vat;
    Total = order.Total;
    _lines.AddRange(order.Lines.Select(line => new InvoiceLine(line)));
    UpdateStatus();
  }

  public Result RecordPayment(decimal amount, PaymentMethod method, string? reference, DateTime nowUtc)
  {
    Guard.Against.NegativeOrZero(amount);
    if (Status == InvoiceStatus.Void) return IsVoid();
    if (!Currency.IsExact(amount)) return TooPrecise();

    if (amount > Balance)
    {
      return BusinessRule.Broken("invoice.overpaid", $"Only {Balance} {Currency.Name} is still owed.");
    }

    AddPayment(amount, method, reference, nowUtc);
    return Result.Success();
  }

  public Result Refund(decimal amount, PaymentMethod method, string? reference, DateTime nowUtc)
  {
    Guard.Against.NegativeOrZero(amount);
    if (Status == InvoiceStatus.Void) return IsVoid();
    if (!Currency.IsExact(amount)) return TooPrecise();

    if (amount > PaidAmount)
    {
      return BusinessRule.Broken("invoice.refund_too_large", $"Only {PaidAmount} {Currency.Name} was paid.");
    }

    AddPayment(-amount, method, reference, nowUtc);
    return Result.Success();
  }

  public Result Void()
  {
    if (PaidAmount > 0)
    {
      return BusinessRule.Broken("invoice.has_payments", "Refund the invoice's payments first.");
    }

    Status = InvoiceStatus.Void;
    Version++;
    return Result.Success();
  }

  /// <summary>
  /// Checks that the invoice may go to the tax authority. It also changes the version, so the invoice can't
  /// become void at the same moment.
  /// </summary>
  public Result StartSendingToTaxAuthority()
  {
    if (Status == InvoiceStatus.Void) return IsVoid();

    Version++;
    return Result.Success();
  }

  /// <summary>
  /// Credits returned copies with their VAT, and returns both amounts. See <c>CustomerReturn.Receive</c>.
  /// </summary>
  internal (decimal Credit, decimal Vat) CreditReturn(BookId bookId, int quantity)
  {
    var credited = _lines.Single(line => line.BookId == bookId).Credit(quantity, Currency);
    CreditedAmount += credited.Credit + credited.Vat;
    UpdateStatus();
    Version++;
    return credited;
  }

  private void AddPayment(decimal amount, PaymentMethod method, string? reference, DateTime nowUtc)
  {
    _payments.Add(new Payment(amount, method, reference, nowUtc));
    PaidAmount += amount;
    UpdateStatus();
    Version++;
  }

  private void UpdateStatus() =>
    Status = PaidAmount >= Total - CreditedAmount ? InvoiceStatus.Paid
      : PaidAmount > 0 ? InvoiceStatus.PartiallyPaid
      : InvoiceStatus.Unpaid;

  private static Result IsVoid() => BusinessRule.Broken("invoice.void", "The invoice is void.");

  private Result TooPrecise() => BusinessRule.Broken("invoice.too_many_decimals",
    $"{Currency.Name} amounts have at most {Currency.DecimalPlaces} decimals.");
}
