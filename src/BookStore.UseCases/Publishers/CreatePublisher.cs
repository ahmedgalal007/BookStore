using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public record CreatePublisherCommand(string Name) : ICommand<Result<PublisherId>>;

public class CreatePublisherHandler(IRepository<Publisher> publishers)
  : ICommandHandler<CreatePublisherCommand, Result<PublisherId>>
{
  public async ValueTask<Result<PublisherId>> Handle(CreatePublisherCommand command, CancellationToken ct)
  {
    var publisher = await publishers.AddAsync(new Publisher(command.Name), ct);
    return publisher.Id;
  }
}
