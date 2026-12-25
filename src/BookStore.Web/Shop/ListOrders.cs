using BookStore.UseCases.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class ListOrders(IMediator mediator)
  : Endpoint<ListShopOrdersRequest,
             Results<Ok<UseCases.PagedResult<ShopOrderSummaryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Orders");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "List your own orders";
      s.Description = "Newest first.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<ShopOrderSummaryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListShopOrdersRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListShopOrdersQuery(User.CustomerId, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListShopOrdersRequest : PagedRequest;

public class ListShopOrdersValidator : PagedRequestValidator<ListShopOrdersRequest>;
