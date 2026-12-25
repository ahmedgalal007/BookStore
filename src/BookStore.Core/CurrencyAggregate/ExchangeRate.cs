namespace BookStore.Core.CurrencyAggregate;

/// <summary>
/// How many units of the base currency (EGP) one unit of another currency is worth.
/// Orders copy the rate when they are created, so changing it never alters existing orders.
/// </summary>
public class ExchangeRate : EntityBase<ExchangeRate, ExchangeRateId>, IAggregateRoot
{
  public const int RateDecimalPlaces = 6;

  public Currency Currency { get; private set; } = null!;
  public decimal RateToBase { get; private set; }
  public DateTime UpdatedAtUtc { get; private set; }

  private ExchangeRate() { }

  public ExchangeRate(Currency currency, decimal rateToBase, DateTime nowUtc)
  {
    if (currency == Currency.Base)
    {
      throw new ArgumentException("The base currency has no exchange rate.", nameof(currency));
    }

    Currency = currency;
    Update(rateToBase, nowUtc);
  }

  public void Update(decimal rateToBase, DateTime nowUtc)
  {
    RateToBase = Guard.Against.NegativeOrZero(Math.Round(rateToBase, RateDecimalPlaces));
    UpdatedAtUtc = nowUtc;
  }
}
