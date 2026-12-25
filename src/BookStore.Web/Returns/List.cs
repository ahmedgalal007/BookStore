using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Returns;

public class List(IMediator mediator)
  : Endpoint<ListReturnsRequest,
             Results<Ok<UseCases.PagedResult<ReturnDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Returns");
    Permissions(StaffPermissions.StoreView);
    Tags("Returns");
    Summary(s =>
    {
      s.Summary = "List returns";
      s.Description = "Newest first. Filter by status.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<ReturnDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListReturnsRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListReturnsQuery(
      ValidationRules.Parse<ReturnStatus>(request.Status), request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListReturnsRequest : PagedRequest
{
  /// <summary>Requested, Received or Cancelled</summary>
  public string? Status { get; set; }
}

public class ListReturnsValidator : PagedRequestValidator<ListReturnsRequest>
{
  public ListReturnsValidator()
  {
    RuleFor(x => x.Status).NameOf<ListReturnsRequest, ReturnStatus>();
  }
}
