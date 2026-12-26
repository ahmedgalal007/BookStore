using BookStore.Core.CategoryAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Publishers;

/// <summary>Changes a series' name and categories. It stays with its publisher, because its books do.</summary>
public record UpdateBookSeriesCommand(BookSeriesId SeriesId, string Name, IReadOnlyCollection<CategoryId> CategoryIds)
  : ICommand<Result>;

public class UpdateBookSeriesHandler(IRepository<BookSeries> series, IReadRepository<Category> categories)
  : ICommandHandler<UpdateBookSeriesCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateBookSeriesCommand command, CancellationToken ct)
  {
    var changed = await series.GetByIdAsync(command.SeriesId, ct);
    if (changed is null) return Result.NotFound();

    var found = await categories.FindAllAsync(command.CategoryIds, ct);
    if (found is null) return CategoryErrors.NotFound();

    changed.Rename(command.Name);
    changed.SetCategories(found);
    await series.SaveChangesAsync(ct);
    return Result.Success();
  }
}
