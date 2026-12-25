using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class ListSeries(IMediator mediator)
  : Endpoint<ListBookSeriesRequest,
             Results<Ok<UseCases.PagedResult<BookSeriesDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Series");
    Permissions(StaffPermissions.StoreView);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "List book series";
      s.Description = "All series, or one publisher's.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<BookSeriesDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListBookSeriesRequest request, CancellationToken ct)
  {
    PublisherId? publisherId = request.PublisherId is { } id ? PublisherId.From(id) : null;
    var result = await mediator.Send(new ListBookSeriesQuery(publisherId, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListBookSeriesRequest : PagedRequest
{
  public int? PublisherId { get; set; }
}

public class ListBookSeriesValidator : PagedRequestValidator<ListBookSeriesRequest>
{
  public ListBookSeriesValidator()
  {
    RuleFor(x => x.PublisherId).GreaterThan(0);
  }
}
