namespace BookStore.Core.CurrencyAggregate;

/// <summary>Converts amounts between currencies through the base currency.</summary>
public class CurrencyConverter(IEnumerable<ExchangeRate> rates)
{
  private readonly Dictionary<Currency, decimal> _ratesToBase =
    rates.ToDictionary(r => r.Currency, r => r.RateToBase);

  public Result<decimal> GetRateToBase(Currency currency)
  {
    if (currency == Currency.Base) return 1m;

    return _ratesToBase.TryGetValue(currency, out var rate)
      ? rate
      : BusinessRule.Broken("currency.no_rate", $"There is no exchange rate for {currency.Name}.");
  }

  public Result<decimal> Convert(decimal amount, Currency from, Currency to)
  {
    if (from == to) return amount;

    var fromRate = GetRateToBase(from);
    if (!fromRate.IsSuccess) return fromRate;

    var toRate = GetRateToBase(to);
    if (!toRate.IsSuccess) return toRate;

    return to.Round(amount * fromRate.Value / toRate.Value);
  }
}
