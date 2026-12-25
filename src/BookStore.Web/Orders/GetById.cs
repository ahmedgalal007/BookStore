using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Orders;

public class GetById(IMediator mediator)
  : Endpoint<GetOrderRequest,
             Results<Ok<OrderDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Orders/{Id:int:min(1)}");
    Permissions(StaffPermissions.StoreView);
    Tags("Orders");
    Summary(s =>
    {
      s.Summary = "Get an order";
      s.Description = "With its books, shipments and returns.";
    });
  }

  public override async Task<Results<Ok<OrderDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetOrderQuery(OrderId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class GetOrderRequest
{
  public int Id { get; set; }
}
