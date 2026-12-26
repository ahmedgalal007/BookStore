using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ListPublisherInventory(IMediator mediator)
  : Endpoint<ListPublisherInventoryRequest,
             Results<Ok<UseCases.PagedResult<PublisherInventoryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Inventory/Publishers");
    Permissions(StaffPermissions.StoreView);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "List the stock of publishers";
      s.Description = "The copies of all books of each publisher. Filter with part of its name.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<PublisherInventoryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListPublisherInventoryRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListPublisherInventoryQuery(request.Search, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListPublisherInventoryRequest : PagedRequest
{
  public string? Search { get; set; }
}

public class ListPublisherInventoryValidator : PagedRequestValidator<ListPublisherInventoryRequest>
{
  public ListPublisherInventoryValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
  }
}
