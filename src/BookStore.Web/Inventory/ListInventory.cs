using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ListInventory(IMediator mediator)
  : Endpoint<ListInventoryRequest,
             Results<Ok<UseCases.PagedResult<InventoryItemDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Inventory");
    Permissions(StaffPermissions.StoreView);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "List the stock of books";
      s.Description = "In the warehouse and at the publishers. Search looks in the title, author and ISBN.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<InventoryItemDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListInventoryRequest request, CancellationToken ct)
  {
    PublisherId? publisherId = request.PublisherId is { } id ? PublisherId.From(id) : null;
    var filter = new InventoryFilter(request.Search, publisherId, request.OnlyLow);
    var result = await mediator.Send(new ListInventoryQuery(filter, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListInventoryRequest : PagedRequest
{
  public string? Search { get; set; }
  public int? PublisherId { get; set; }

  /// <summary>Only books that are low</summary>
  [BindFrom("only_low")]
  public bool OnlyLow { get; set; }
}

public class ListInventoryValidator : PagedRequestValidator<ListInventoryRequest>
{
  public ListInventoryValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
    RuleFor(x => x.PublisherId).GreaterThan(0);
  }
}
