using BookStore.UseCases.Categories;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class ListCategories(IMediator mediator)
  : EndpointWithoutRequest<Results<Ok<IReadOnlyList<CategoryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Categories");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "List the categories that have books for sale";
      s.Description = "By name. No account is needed.";
    });
  }

  public override async Task<Results<Ok<IReadOnlyList<CategoryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new ListCategoriesQuery(OnlyForSale: true), ct);
    return result.ToOk();
  }
}
