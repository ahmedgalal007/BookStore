using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public record GetPublisherQuery(PublisherId PublisherId) : IQuery<Result<PublisherDto>>;

public class GetPublisherHandler(IPublisherQueryService queries) : IQueryHandler<GetPublisherQuery, Result<PublisherDto>>
{
  public async ValueTask<Result<PublisherDto>> Handle(GetPublisherQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.PublisherId, ct) is { } publisher ? publisher : Result.NotFound();
}
