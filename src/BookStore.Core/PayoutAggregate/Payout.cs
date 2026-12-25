using BookStore.Core.CurrencyAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.Core.PayoutAggregate;

/// <summary>Money that the distributor paid to a publisher, in EGP. This is a record: nothing is sent to a bank.</summary>
public class Payout : EntityBase<Payout, PayoutId>, IAggregateRoot
{
  public PublisherId PublisherId { get; private set; }
  public decimal Amount { get; private set; }
  public PaymentMethod Method { get; private set; } = null!;
  public string? Reference { get; private set; }
  public DateOnly PaidOn { get; private set; }
  public DateTime RecordedAtUtc { get; private set; }

  /// <summary>Set when the payout was recorded by mistake. It stays on record but no longer counts.</summary>
  public DateTime? CancelledAtUtc { get; private set; }

  private Payout() { }

  /// <param name="publisher">Who was paid.</param>
  /// <param name="balance">What the publisher is owed now, due or not.</param>
  /// <param name="amount">What was paid.</param>
  /// <param name="method">How it was paid.</param>
  /// <param name="reference">Such as a transfer or cheque number.</param>
  /// <param name="paidOn">The business day of the payment.</param>
  /// <param name="nowUtc">The current time.</param>
  public static Result<Payout> Record(Publisher publisher, decimal balance, decimal amount, PaymentMethod method,
    string? reference, DateOnly paidOn, DateTime nowUtc)
  {
    Guard.Against.NegativeOrZero(amount);

    if (!Currency.Base.IsExact(amount))
    {
      return BusinessRule.Broken("payout.too_many_decimals",
        $"{Currency.Base.Name} amounts have at most {Currency.Base.DecimalPlaces} decimals.");
    }

    if (amount > balance)
    {
      return BusinessRule.Broken("payout.more_than_owed", $"The publisher is owed {balance} {Currency.Base.Name}.");
    }

    publisher.CountPayout();
    return new Payout
    {
      PublisherId = publisher.Id,
      Amount = amount,
      Method = method,
      Reference = string.IsNullOrWhiteSpace(reference)
        ? null
        : Guard.Against.StringTooLong(reference.Trim(), Payment.ReferenceMaxLength),
      PaidOn = paidOn,
      RecordedAtUtc = nowUtc
    };
  }

  public Result Cancel(DateTime nowUtc)
  {
    if (CancelledAtUtc is not null)
    {
      return BusinessRule.Broken("payout.already_cancelled", "The payout is already cancelled.");
    }

    CancelledAtUtc = nowUtc;
    return Result.Success();
  }
}
