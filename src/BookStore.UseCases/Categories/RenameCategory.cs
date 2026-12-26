using BookStore.Core.CategoryAggregate;

namespace BookStore.UseCases.Categories;

public record RenameCategoryCommand(CategoryId CategoryId, string Name) : ICommand<Result>;

public class RenameCategoryHandler(IRepository<Category> categories) : ICommandHandler<RenameCategoryCommand, Result>
{
  public async ValueTask<Result> Handle(RenameCategoryCommand command, CancellationToken ct)
  {
    var category = await categories.GetByIdAsync(command.CategoryId, ct);
    if (category is null) return Result.NotFound();

    var sameName = await categories.FirstOrDefaultAsync(new CategoryByNameSpec(command.Name), ct);
    if (sameName is not null && sameName.Id != category.Id) return CategoryErrors.NameTaken();

    category.Rename(command.Name);
    await categories.SaveChangesAsync(ct);
    return Result.Success();
  }
}
