using BookStore.Core;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public record CreateBookSeriesCommand(PublisherId PublisherId, string Name) : ICommand<Result<BookSeriesId>>;

public class CreateBookSeriesHandler(IReadRepository<Publisher> publishers, IRepository<BookSeries> series)
  : ICommandHandler<CreateBookSeriesCommand, Result<BookSeriesId>>
{
  public async ValueTask<Result<BookSeriesId>> Handle(CreateBookSeriesCommand command, CancellationToken ct)
  {
    if (await publishers.GetByIdAsync(command.PublisherId, ct) is null)
    {
      return BusinessRule.Broken("publisher.not_found", "The publisher doesn't exist.");
    }

    var created = await series.AddAsync(new BookSeries(command.PublisherId, command.Name), ct);
    return created.Id;
  }
}
