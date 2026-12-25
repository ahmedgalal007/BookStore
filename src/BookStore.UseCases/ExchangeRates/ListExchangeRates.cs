using BookStore.Core.CurrencyAggregate;

namespace BookStore.UseCases.ExchangeRates;

/// <param name="Currency">The ISO code.</param>
/// <param name="DecimalPlaces">Decimals in the currency's amounts.</param>
/// <param name="RateToBase">EGP per unit, or null when no rate is set and the currency can't be used yet.</param>
/// <param name="UpdatedAtUtc">When the rate was last set.</param>
public record ExchangeRateDto(string Currency, int DecimalPlaces, decimal? RateToBase, DateTime? UpdatedAtUtc);

public record ListExchangeRatesQuery : IQuery<Result<IReadOnlyList<ExchangeRateDto>>>;

public class ListExchangeRatesHandler(IReadRepository<ExchangeRate> rates)
  : IQueryHandler<ListExchangeRatesQuery, Result<IReadOnlyList<ExchangeRateDto>>>
{
  public async ValueTask<Result<IReadOnlyList<ExchangeRateDto>>> Handle(ListExchangeRatesQuery query,
    CancellationToken ct)
  {
    var byCurrency = (await rates.ListAsync(ct)).ToDictionary(rate => rate.Currency);

    return Currency.List
      .OrderByDescending(currency => currency == Currency.Base)
      .ThenBy(currency => currency.Name)
      .Select(currency =>
      {
        var rate = byCurrency.GetValueOrDefault(currency);
        return new ExchangeRateDto(currency.Name, currency.DecimalPlaces,
          currency == Currency.Base ? 1 : rate?.RateToBase, rate?.UpdatedAtUtc);
      })
      .ToList();
  }
}
