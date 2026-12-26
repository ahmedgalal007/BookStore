using BookStore.Core.CategoryAggregate;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Categories;

public class Create(IMediator mediator)
  : Endpoint<CreateCategoryRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Categories");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Categories");
    Summary(s =>
    {
      s.Summary = "Add a category";
      s.Description = "Names are unique.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateCategoryRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CreateCategoryCommand(request.Name), ct);
    return result.ToCreated("/Categories", id => id.Value);
  }
}

public class CreateCategoryRequest
{
  public string Name { get; set; } = string.Empty;
}

public class CreateCategoryValidator : Validator<CreateCategoryRequest>
{
  public CreateCategoryValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Category.NameMaxLength);
  }
}
