using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class List(IMediator mediator)
  : Endpoint<ListPublishersRequest,
             Results<Ok<UseCases.PagedResult<PublisherDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Publishers");
    Permissions(StaffPermissions.StoreView);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "List publishers";
      s.Description = "Sorted by name. Filter with part of the name.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<PublisherDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListPublishersRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListPublishersQuery(request.Search, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListPublishersRequest : PagedRequest
{
  public string? Search { get; set; }
}

public class ListPublishersValidator : PagedRequestValidator<ListPublishersRequest>
{
  public ListPublishersValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
  }
}
