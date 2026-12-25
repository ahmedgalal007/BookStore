using BookStore.UseCases.Shop.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop.Accounts;

public class SignOut(IMediator mediator)
  : EndpointWithoutRequest<
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Auth/SignOut");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Sign out as a customer";
      s.Description = "Ends the session of the token.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new SignOutCustomerCommand(User.CustomerSessionId), ct);
    return result.ToNoContent();
  }
}
