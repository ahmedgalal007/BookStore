using BookStore.Core.CurrencyAggregate;
using BookStore.UseCases.ExchangeRates;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ExchangeRates;

public class Set(IMediator mediator)
  : Endpoint<SetExchangeRateRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/ExchangeRates/{Currency}");
    Permissions(StaffPermissions.ExchangeRatesManage);
    Tags("ExchangeRates");
    Summary(s =>
    {
      s.Summary = "Set an exchange rate";
      s.Description = "New orders use the new rate. Existing orders keep theirs.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SetExchangeRateRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new SetExchangeRateCommand(Currency.FromName(request.Currency), request.RateToBase), ct);
    return result.ToNoContent();
  }
}

public class SetExchangeRateRequest
{
  public string Currency { get; set; } = string.Empty;

  /// <summary>EGP per unit of the currency</summary>
  public decimal RateToBase { get; set; }
}

public class SetExchangeRateValidator : Validator<SetExchangeRateRequest>
{
  public SetExchangeRateValidator()
  {
    RuleFor(x => x.Currency).NotEmpty().NameOf<SetExchangeRateRequest, Currency>();
    RuleFor(x => x.RateToBase).InclusiveBetween(0.000001m, 1_000_000);
  }
}
