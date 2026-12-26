using BookStore.Core.CategoryAggregate;

namespace BookStore.UseCases.Categories;

/// <summary>Deletes a category. Its books and series stay, without it.</summary>
public record DeleteCategoryCommand(CategoryId CategoryId) : ICommand<Result>;

public class DeleteCategoryHandler(IRepository<Category> categories) : ICommandHandler<DeleteCategoryCommand, Result>
{
  public async ValueTask<Result> Handle(DeleteCategoryCommand command, CancellationToken ct)
  {
    var category = await categories.GetByIdAsync(command.CategoryId, ct);
    if (category is null) return Result.NotFound();

    // The database takes the books and series out of it.
    await categories.DeleteAsync(category, ct);
    return Result.Success();
  }
}
