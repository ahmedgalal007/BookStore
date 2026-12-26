using BookStore.Core;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Publishers;

public record CreateBookSeriesCommand(PublisherId PublisherId, string Name,
  IReadOnlyCollection<CategoryId> CategoryIds) : ICommand<Result<BookSeriesId>>;

public class CreateBookSeriesHandler(IReadRepository<Publisher> publishers, IRepository<BookSeries> series,
  IReadRepository<Category> categories)
  : ICommandHandler<CreateBookSeriesCommand, Result<BookSeriesId>>
{
  public async ValueTask<Result<BookSeriesId>> Handle(CreateBookSeriesCommand command, CancellationToken ct)
  {
    if (await publishers.GetByIdAsync(command.PublisherId, ct) is null)
    {
      return BusinessRule.Broken("publisher.not_found", "The publisher doesn't exist.");
    }

    var found = await categories.FindAllAsync(command.CategoryIds, ct);
    if (found is null) return CategoryErrors.NotFound();

    var created = new BookSeries(command.PublisherId, command.Name);
    created.SetCategories(found);
    await series.AddAsync(created, ct);
    return created.Id;
  }
}
