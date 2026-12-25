using BookStore.UseCases.Activity;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Activity;

public class ListPeople(IMediator mediator)
  : EndpointWithoutRequest<Results<Ok<IReadOnlyList<ActivityPersonDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Activity/People");
    Permissions(StaffPermissions.ActivityView);
    Tags("Activity");
    Summary(s =>
    {
      s.Summary = "List the names to filter the activity by";
      s.Description = "Everyone with a staff account, also those whose account is off.";
    });
  }

  public override async Task<Results<Ok<IReadOnlyList<ActivityPersonDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct) => (await mediator.Send(new ListActivityPeopleQuery(), ct)).ToOk();
}
