using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class Change(IMediator mediator)
  : Endpoint<ChangePurchaseOrderRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/PurchaseOrders/{Id:int:min(1)}");
    Permissions(StaffPermissions.StockAdjust);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "Change a draft";
      s.Description = "Replaces its books and notes. An order that was sent can't be changed.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ChangePurchaseOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ChangePurchaseOrderCommand(PurchaseOrderId.From(request.Id), request.GetItems(),
      request.Notes), ct);
    return result.ToNoContent();
  }
}

public class ChangePurchaseOrderRequest : PurchaseOrderContent
{
  public int Id { get; set; }
}

public class ChangePurchaseOrderValidator : Validator<ChangePurchaseOrderRequest>
{
  public ChangePurchaseOrderValidator() => Include(new PurchaseOrderContentValidator());
}
