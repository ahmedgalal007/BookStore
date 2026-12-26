using BookStore.Core.CategoryAggregate;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Categories;

public class Update(IMediator mediator)
  : Endpoint<UpdateCategoryRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Categories/{Id:int:min(1)}");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Categories");
    Summary(s =>
    {
      s.Summary = "Rename a category";
      s.Description = "Its books and series stay in it.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateCategoryRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RenameCategoryCommand(CategoryId.From(request.Id), request.Name), ct);
    return result.ToNoContent();
  }
}

public class UpdateCategoryRequest
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
}

public class UpdateCategoryValidator : Validator<UpdateCategoryRequest>
{
  public UpdateCategoryValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Category.NameMaxLength);
  }
}
