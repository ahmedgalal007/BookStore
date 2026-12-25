using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Staff;

public class List(IMediator mediator)
  : Endpoint<ListStaffRequest,
             Results<Ok<UseCases.PagedResult<StaffMemberDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Staff");
    Permissions(StaffPermissions.StaffManage);
    Tags("Staff");
    Summary(s =>
    {
      s.Summary = "List staff";
      s.Description = "Search looks in the name and email.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<StaffMemberDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListStaffRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListStaffQuery(request.Search, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListStaffRequest : PagedRequest
{
  public string? Search { get; set; }
}

public class ListStaffValidator : PagedRequestValidator<ListStaffRequest>
{
  public ListStaffValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
  }
}
