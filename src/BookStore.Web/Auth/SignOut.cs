using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Auth;

public class SignOut(IMediator mediator)
  : EndpointWithoutRequest<
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Auth/SignOut");
    Tags("Auth");
    Summary(s =>
    {
      s.Summary = "Sign out";
      s.Description = "Ends the session of the token.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new SignOutCommand(User.SessionId), ct);
    return result.ToNoContent();
  }
}
