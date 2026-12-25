namespace BookStore.Core.PublisherAggregate;

public class Publisher : EntityBase<Publisher, PublisherId>, IAggregateRoot
{
  public const int NameMaxLength = 200;
  public const int PaymentDaysMax = 365;

  public string Name { get; private set; } = null!;

  /// <summary>The part of each sale that belongs to the publisher.</summary>
  public decimal SharePercent { get; private set; } = 60;
  public ShareBasis ShareBasis { get; private set; } = ShareBasis.SalePrice;

  /// <summary>Days between the invoice and the day the publisher's share is due.</summary>
  public int PaymentDays { get; private set; } = 30;

  /// <summary>
  /// Changes with every payout, so that two people paying the publisher at once can't pay the same debt twice.
  /// </summary>
  public int PayoutVersion { get; private set; }

  private Publisher() { }

  public Publisher(string name) => Rename(name);

  public void Rename(string name) =>
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);

  /// <summary>Changes the terms of later sales. Earlier sales keep the share they were made with.</summary>
  public void SetPayoutTerms(decimal sharePercent, ShareBasis shareBasis, int paymentDays)
  {
    SharePercent = Guard.Against.OutOfRange(sharePercent, nameof(sharePercent), 0, 100);
    ShareBasis = shareBasis;
    PaymentDays = Guard.Against.OutOfRange(paymentDays, nameof(paymentDays), 0, PaymentDaysMax);
  }

  internal void CountPayout() => PayoutVersion++;
}
