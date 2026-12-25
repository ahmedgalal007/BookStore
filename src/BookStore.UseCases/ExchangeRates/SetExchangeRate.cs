using BookStore.Core;
using BookStore.Core.CurrencyAggregate;

namespace BookStore.UseCases.ExchangeRates;

public record SetExchangeRateCommand(Currency Currency, decimal RateToBase) : ICommand<Result>;

public class SetExchangeRateHandler(IRepository<ExchangeRate> rates, TimeProvider clock)
  : ICommandHandler<SetExchangeRateCommand, Result>
{
  public async ValueTask<Result> Handle(SetExchangeRateCommand command, CancellationToken ct)
  {
    if (command.Currency == Currency.Base)
    {
      return BusinessRule.Broken("currency.base_rate_is_fixed", "The base currency's rate is always 1.");
    }

    var now = clock.GetUtcNow().UtcDateTime;
    var rate = (await rates.ListAsync(ct)).SingleOrDefault(r => r.Currency == command.Currency);
    if (rate is null)
    {
      await rates.AddAsync(new ExchangeRate(command.Currency, command.RateToBase, now), ct);
    }
    else
    {
      rate.Update(command.RateToBase, now);
      await rates.SaveChangesAsync(ct);
    }

    return Result.Success();
  }
}
