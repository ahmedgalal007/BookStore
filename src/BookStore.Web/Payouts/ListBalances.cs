using BookStore.UseCases.Payouts;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Payouts;

public class ListBalances(IMediator mediator)
  : Endpoint<ListPublisherBalancesRequest,
             Results<Ok<UseCases.PagedResult<PublisherBalanceDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Publishers/Balances");
    Permissions(StaffPermissions.PayoutsManage);
    Tags("Payouts");
    Summary(s =>
    {
      s.Summary = "List what publishers are owed";
      s.Description = "In EGP, the largest due amounts first. Filter with part of the publisher's name.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<PublisherBalanceDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListPublisherBalancesRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new ListPublisherBalancesQuery(request.Search, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListPublisherBalancesRequest : PagedRequest
{
  public string? Search { get; set; }
}

public class ListPublisherBalancesValidator : PagedRequestValidator<ListPublisherBalancesRequest>
{
  public ListPublisherBalancesValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
  }
}
