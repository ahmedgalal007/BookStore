using BookStore.UseCases.Categories;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Categories;

public class List(IMediator mediator)
  : EndpointWithoutRequest<Results<Ok<IReadOnlyList<CategoryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Categories");
    Permissions(StaffPermissions.StoreView);
    Tags("Categories");
    Summary(s =>
    {
      s.Summary = "List categories";
      s.Description = "All of them by name, with the number of their books. Books of a series in the category count too.";
    });
  }

  public override async Task<Results<Ok<IReadOnlyList<CategoryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new ListCategoriesQuery(), ct);
    return result.ToOk();
  }
}
