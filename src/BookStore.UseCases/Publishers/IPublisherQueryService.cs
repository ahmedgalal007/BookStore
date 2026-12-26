using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Publishers;

public interface IPublisherQueryService
{
  Task<PagedResult<PublisherDto>> ListAsync(string? search, int page, int perPage, CancellationToken ct);
  Task<PublisherDto?> GetAsync(PublisherId publisherId, CancellationToken ct);
  Task<PagedResult<BookSeriesDto>> ListSeriesAsync(PublisherId? publisherId, int page, int perPage, CancellationToken ct);
}
