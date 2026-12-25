using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public record RenamePublisherCommand(PublisherId PublisherId, string Name) : ICommand<Result>;

public class RenamePublisherHandler(IRepository<Publisher> publishers)
  : ICommandHandler<RenamePublisherCommand, Result>
{
  public async ValueTask<Result> Handle(RenamePublisherCommand command, CancellationToken ct)
  {
    var publisher = await publishers.GetByIdAsync(command.PublisherId, ct);
    if (publisher is null) return Result.NotFound();

    publisher.Rename(command.Name);
    await publishers.SaveChangesAsync(ct);
    return Result.Success();
  }
}
