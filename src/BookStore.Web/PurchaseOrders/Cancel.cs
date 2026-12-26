using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class Cancel(IMediator mediator)
  : Endpoint<PurchaseOrderRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/PurchaseOrders/{Id:int:min(1)}/Cancel");
    Permissions(StaffPermissions.StockAdjust);
    Tags("PurchaseOrders");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel a purchase order";
      s.Description = "Or the rest of it, when a part has arrived. Those copies stay in the warehouse.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(PurchaseOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelPurchaseOrderCommand(PurchaseOrderId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}
