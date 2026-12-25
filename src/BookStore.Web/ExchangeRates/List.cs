using BookStore.UseCases.ExchangeRates;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ExchangeRates;

public class List(IMediator mediator)
  : EndpointWithoutRequest<Results<Ok<IReadOnlyList<ExchangeRateDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/ExchangeRates");
    Permissions(StaffPermissions.StoreView);
    Tags("ExchangeRates");
    Summary(s =>
    {
      s.Summary = "List currencies and exchange rates";
      s.Description = "Rates are EGP per unit. A currency without a rate can't be used in orders yet.";
    });
  }

  public override async Task<Results<Ok<IReadOnlyList<ExchangeRateDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new ListExchangeRatesQuery(), ct);
    return result.ToOk();
  }
}
