using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Publishers;

namespace BookStore.Infrastructure.Data.Queries;

public class PublisherQueryService(AppDbContext db) : IPublisherQueryService
{
  public Task<UseCases.PagedResult<PublisherDto>> ListAsync(string? search, int page, int perPage,
    CancellationToken ct)
  {
    var publishers = db.Publishers.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
      var text = search.Trim().ToLower();
      publishers = publishers.Where(p => p.Name.ToLower().Contains(text));
    }

    return publishers
      .OrderBy(p => p.Name).ThenBy(p => p.Id)
      .Select(p => new PublisherDto(p.Id.Value, p.Name))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public Task<PublisherDto?> GetAsync(PublisherId publisherId, CancellationToken ct) =>
    db.Publishers.Where(p => p.Id == publisherId).Select(p => new PublisherDto(p.Id.Value, p.Name))
      .SingleOrDefaultAsync(ct);

  public Task<UseCases.PagedResult<BookSeriesDto>> ListSeriesAsync(PublisherId? publisherId, int page, int perPage,
    CancellationToken ct)
  {
    var series = db.BookSeries.AsNoTracking();
    if (publisherId is { } id) series = series.Where(s => s.PublisherId == id);

    return series
      .Join(db.Publishers, s => s.PublisherId, p => p.Id, (s, p) => new { Series = s, Publisher = p })
      .OrderBy(x => x.Series.Name).ThenBy(x => x.Series.Id)
      .Select(x => new BookSeriesDto(x.Series.Id.Value, x.Series.Name, x.Publisher.Id.Value, x.Publisher.Name,
        x.Series.Categories.Join(db.Categories, link => link.CategoryId, c => c.Id, (link, c) => c)
          .OrderBy(c => c.Name).Select(c => new CategoryNameDto(c.Id.Value, c.Name)).ToList()))
      .ToPagedResultAsync(page, perPage, ct);
  }
}
