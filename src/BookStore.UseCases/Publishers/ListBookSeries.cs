using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public record ListBookSeriesQuery(PublisherId? PublisherId, int Page, int PerPage)
  : IQuery<Result<PagedResult<BookSeriesDto>>>;

public class ListBookSeriesHandler(IPublisherQueryService queries)
  : IQueryHandler<ListBookSeriesQuery, Result<PagedResult<BookSeriesDto>>>
{
  public async ValueTask<Result<PagedResult<BookSeriesDto>>> Handle(ListBookSeriesQuery query, CancellationToken ct) =>
    await queries.ListSeriesAsync(query.PublisherId, query.Page, query.PerPage, ct);
}
