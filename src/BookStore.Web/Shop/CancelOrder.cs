using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class CancelOrder(IMediator mediator)
  : Endpoint<ShopOrderRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Orders/{Id:int:min(1)}/Cancel");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel one of your own orders";
      s.Description = "Only until staff confirm it.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ShopOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelShopOrderCommand(User.CustomerId, OrderId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}
