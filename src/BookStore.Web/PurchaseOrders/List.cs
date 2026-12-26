using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class List(IMediator mediator)
  : Endpoint<ListPurchaseOrdersRequest,
             Results<Ok<UseCases.PagedResult<PurchaseOrderSummaryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/PurchaseOrders");
    Permissions(StaffPermissions.StoreView);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "List purchase orders";
      s.Description = "Newest first. Filter by status or publisher, or list only those that aren't finished.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<PurchaseOrderSummaryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListPurchaseOrdersRequest request, CancellationToken ct)
  {
    PublisherId? publisherId = request.PublisherId is { } id ? PublisherId.From(id) : null;
    var filter = new PurchaseOrderFilter(ValidationRules.Parse<PurchaseOrderStatus>(request.Status), publisherId,
      request.OnlyOpen);
    var result = await mediator.Send(new ListPurchaseOrdersQuery(filter, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListPurchaseOrdersRequest : PagedRequest
{
  /// <summary>Draft, Sent, PartiallyReceived, Received, Closed or Cancelled</summary>
  public string? Status { get; set; }
  public int? PublisherId { get; set; }

  /// <summary>Only drafts, and orders with copies that are still to arrive</summary>
  [BindFrom("only_open")]
  public bool OnlyOpen { get; set; }
}

public class ListPurchaseOrdersValidator : PagedRequestValidator<ListPurchaseOrdersRequest>
{
  public ListPurchaseOrdersValidator()
  {
    RuleFor(x => x.Status).NameOf<ListPurchaseOrdersRequest, PurchaseOrderStatus>();
    RuleFor(x => x.PublisherId).GreaterThan(0);
  }
}
