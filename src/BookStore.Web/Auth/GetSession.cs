using BookStore.UseCases.Staff;
using BookStore.Web.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Auth;

public class GetSession : EndpointWithoutRequest<Ok<CurrentStaffDto>>
{
  public override void Configure()
  {
    Get("/Auth/Session");
    Tags("Auth");
    Summary(s =>
    {
      s.Summary = "Who is signed in";
      s.Description = "With their roles and permissions. While they must change their password they have no permissions.";
    });
  }

  public override Task<Ok<CurrentStaffDto>> ExecuteAsync(CancellationToken ct) =>
    Task.FromResult(TypedResults.Ok(User.ToCurrentStaff()));
}
