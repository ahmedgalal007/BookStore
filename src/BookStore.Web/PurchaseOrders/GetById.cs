using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class GetById(IMediator mediator)
  : Endpoint<PurchaseOrderRequest,
             Results<Ok<PurchaseOrderDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/PurchaseOrders/{Id:int:min(1)}");
    Permissions(StaffPermissions.StoreView);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "Get a purchase order";
      s.Description = "With its books, and how many copies of each have arrived.";
    });
  }

  public override async Task<Results<Ok<PurchaseOrderDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(PurchaseOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetPurchaseOrderQuery(PurchaseOrderId.From(request.Id)), ct);
    return result.ToOk();
  }
}
