using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shipments;

public class List(IMediator mediator)
  : Endpoint<ListShipmentsRequest,
             Results<Ok<UseCases.PagedResult<ShipmentDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shipments");
    Permissions(StaffPermissions.StoreView);
    Tags("Shipments");
    Summary(s =>
    {
      s.Summary = "List shipments";
      s.Description = "Newest first. Filter by status.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<ShipmentDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListShipmentsRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListShipmentsQuery(
      ValidationRules.Parse<ShipmentStatus>(request.Status), request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListShipmentsRequest : PagedRequest
{
  /// <summary>Preparing, Shipped, Delivered or Cancelled</summary>
  public string? Status { get; set; }
}

public class ListShipmentsValidator : PagedRequestValidator<ListShipmentsRequest>
{
  public ListShipmentsValidator()
  {
    RuleFor(x => x.Status).NameOf<ListShipmentsRequest, ShipmentStatus>();
  }
}
