using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class GetOrder(IMediator mediator)
  : Endpoint<ShopOrderRequest,
             Results<Ok<ShopOrderDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Orders/{Id:int:min(1)}");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Get one of your own orders";
      s.Description = "With its books, shipments and what is still to be paid.";
    });
  }

  public override async Task<Results<Ok<ShopOrderDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ShopOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetShopOrderQuery(User.CustomerId, OrderId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class ShopOrderRequest
{
  public int Id { get; set; }
}
