using BookStore.Core.CategoryAggregate;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Categories;

public class Delete(IMediator mediator)
  : Endpoint<DeleteCategoryRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Delete("/Categories/{Id:int:min(1)}");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Categories");
    Summary(s =>
    {
      s.Summary = "Delete a category";
      s.Description = "Its books and series are kept, without the category.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(DeleteCategoryRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new DeleteCategoryCommand(CategoryId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class DeleteCategoryRequest
{
  public int Id { get; set; }
}
