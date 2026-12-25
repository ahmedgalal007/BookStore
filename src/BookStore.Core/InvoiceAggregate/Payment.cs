namespace BookStore.Core.InvoiceAggregate;

/// <summary>Money received for an invoice. A refund has a negative amount.</summary>
public class Payment
{
  public const int ReferenceMaxLength = 100;

  public decimal Amount { get; private set; }
  public PaymentMethod Method { get; private set; } = null!;
  public string? Reference { get; private set; }
  public DateTime PaidAtUtc { get; private set; }

  private Payment() { }

  internal Payment(decimal amount, PaymentMethod method, string? reference, DateTime nowUtc)
  {
    Amount = amount;
    Method = method;
    Reference = string.IsNullOrWhiteSpace(reference)
      ? null
      : Guard.Against.StringTooLong(reference.Trim(), ReferenceMaxLength);
    PaidAtUtc = nowUtc;
  }
}
