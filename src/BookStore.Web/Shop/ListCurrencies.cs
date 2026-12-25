using BookStore.UseCases.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class ListCurrencies(IMediator mediator)
  : EndpointWithoutRequest<
             Results<Ok<IReadOnlyList<string>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Currencies");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "List the currencies customers can buy in";
      s.Description = "EGP comes first.";
    });
  }

  public override async Task<Results<Ok<IReadOnlyList<string>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new ListShopCurrenciesQuery(), ct);
    return result.ToOk();
  }
}
