using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Orders;

public class List(IMediator mediator)
  : Endpoint<ListOrdersRequest,
             Results<Ok<UseCases.PagedResult<OrderSummaryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Orders");
    Permissions(StaffPermissions.StoreView);
    Tags("Orders");
    Summary(s =>
    {
      s.Summary = "List orders";
      s.Description = "Newest first. Filter by status or customer.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<OrderSummaryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListOrdersRequest request, CancellationToken ct)
  {
    CustomerId? customerId = request.CustomerId is { } id ? CustomerId.From(id) : null;
    var result = await mediator.Send(new ListOrdersQuery(
      ValidationRules.Parse<OrderStatus>(request.Status), customerId, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListOrdersRequest : PagedRequest
{
  /// <summary>Pending, Confirmed, PartiallyShipped, Shipped, Delivered or Cancelled</summary>
  public string? Status { get; set; }
  public int? CustomerId { get; set; }
}

public class ListOrdersValidator : PagedRequestValidator<ListOrdersRequest>
{
  public ListOrdersValidator()
  {
    RuleFor(x => x.Status).NameOf<ListOrdersRequest, OrderStatus>();
    RuleFor(x => x.CustomerId).GreaterThan(0);
  }
}
