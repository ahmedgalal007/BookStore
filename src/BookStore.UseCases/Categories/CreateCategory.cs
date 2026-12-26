using BookStore.Core.CategoryAggregate;

namespace BookStore.UseCases.Categories;

public record CreateCategoryCommand(string Name) : ICommand<Result<CategoryId>>;

public class CreateCategoryHandler(IRepository<Category> categories)
  : ICommandHandler<CreateCategoryCommand, Result<CategoryId>>
{
  public async ValueTask<Result<CategoryId>> Handle(CreateCategoryCommand command, CancellationToken ct)
  {
    if (await categories.AnyAsync(new CategoryByNameSpec(command.Name), ct)) return CategoryErrors.NameTaken();

    var category = await categories.AddAsync(new Category(command.Name), ct);
    return category.Id;
  }
}
