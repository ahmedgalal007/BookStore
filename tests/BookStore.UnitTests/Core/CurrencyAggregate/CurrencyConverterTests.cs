using BookStore.Core.CurrencyAggregate;

namespace BookStore.UnitTests.Core.CurrencyAggregate;

public class CurrencyConverterTests
{
  private readonly CurrencyConverter _converter = new([
    new ExchangeRate(Currency.USD, 50, DateTime.UtcNow),
    new ExchangeRate(Currency.KWD, 160, DateTime.UtcNow)
  ]);

  [Fact]
  public void ConvertsThroughTheBaseCurrency()
  {
    _converter.Convert(100, Currency.EGP, Currency.USD).Value.ShouldBe(2);
    _converter.Convert(2, Currency.USD, Currency.EGP).Value.ShouldBe(100);
    _converter.Convert(10, Currency.USD, Currency.KWD).Value.ShouldBe(3.125m);
  }

  [Fact]
  public void RoundsToTheTargetCurrency() =>
    _converter.Convert(100, Currency.EGP, Currency.KWD).Value.ShouldBe(0.625m);

  [Fact]
  public void FailsWithoutARate() =>
    _converter.Convert(100, Currency.EGP, Currency.EUR).ValidationErrors.Single().ErrorCode.ShouldBe("currency.no_rate");
}
