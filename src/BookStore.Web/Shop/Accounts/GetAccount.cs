using BookStore.UseCases.Shop.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class GetAccount(IMediator mediator)
  : EndpointWithoutRequest<
             Results<Ok<CustomerAccountDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Account");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Get your customer account";
      s.Description = "With the phone and address of your last order.";
    });
  }

  public override async Task<Results<Ok<CustomerAccountDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new GetCustomerAccountQuery(User.CustomerAccountId), ct);
    return result.ToOk();
  }
}
