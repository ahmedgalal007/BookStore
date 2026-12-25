using BookStore.Core.CurrencyAggregate;

namespace BookStore.UseCases.Shop;

/// <summary>The currencies that customers can buy in: EGP and those with an exchange rate.</summary>
public record ListShopCurrenciesQuery : IQuery<Result<IReadOnlyList<string>>>;

public class ListShopCurrenciesHandler(IReadRepository<ExchangeRate> rates)
  : IQueryHandler<ListShopCurrenciesQuery, Result<IReadOnlyList<string>>>
{
  public async ValueTask<Result<IReadOnlyList<string>>> Handle(ListShopCurrenciesQuery query, CancellationToken ct)
  {
    var names = (await rates.ListAsync(ct)).Select(rate => rate.Currency.Name).Order();
    return Result.Success<IReadOnlyList<string>>([Currency.Base.Name, .. names]);
  }
}
