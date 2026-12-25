using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Orders;

public class Cancel(IMediator mediator)
  : Endpoint<CancelOrderRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Orders/{Id:int:min(1)}/Cancel");
    Permissions(StaffPermissions.OrdersManage);
    Tags("Orders");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel an order";
      s.Description = "Only before anything is shipped. Returns the copies to the stock and voids the invoice.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelOrderCommand(OrderId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class CancelOrderRequest
{
  public int Id { get; set; }
}
