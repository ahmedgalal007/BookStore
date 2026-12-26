using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Categories;

namespace BookStore.Infrastructure.Data.Queries;

public class BookQueryService(AppDbContext db) : IBookQueryService
{
  public Task<UseCases.PagedResult<BookDto>> ListAsync(BookFilter filter, int page, int perPage, CancellationToken ct)
  {
    var books = db.Books.AsNoTracking();
    if (filter.PublisherId is { } publisherId) books = books.Where(b => b.PublisherId == publisherId);
    if (filter.SeriesId is { } seriesId) books = books.Where(b => b.SeriesId == seriesId);
    if (filter.CategoryId is { } categoryId)
    {
      books = books.Where(b => b.Categories.Any(link => link.CategoryId == categoryId)
        || db.BookSeries.Any(s => s.Id == b.SeriesId && s.Categories.Any(link => link.CategoryId == categoryId)));
    }

    if (filter.OnlyActive) books = books.Where(b => b.IsActive);
    if (!string.IsNullOrWhiteSpace(filter.Search))
    {
      var text = filter.Search.Trim().ToLower();
      books = books.Where(b => b.Title.ToLower().Contains(text)
        || (b.Author != null && b.Author.ToLower().Contains(text))
        || (b.Isbn != null && b.Isbn.Contains(text)));
    }

    var sorted = filter.SeriesId is null
      ? books.OrderBy(b => b.Title)
      : books.OrderBy(b => b.NumberInSeries).ThenBy(b => b.Title);
    return ToDto(sorted.ThenBy(b => b.Id), withDescription: false).ToPagedResultAsync(page, perPage, ct);
  }

  public Task<BookDto?> GetAsync(BookId bookId, CancellationToken ct) =>
    ToDto(db.Books.AsNoTracking().Where(b => b.Id == bookId), withDescription: true).SingleOrDefaultAsync(ct);

  public Task<byte[]?> GetCoverAsync(BookCoverId coverId, bool isSmall, CancellationToken ct)
  {
    var covers = db.BookCovers.Where(c => c.Id == coverId);
    return (isSmall ? covers.Select(c => c.Small) : covers.Select(c => c.Large)).SingleOrDefaultAsync(ct);
  }

  private IQueryable<BookDto> ToDto(IQueryable<Book> books, bool withDescription) =>
    books.Select(b => new BookDto(
      b.Id.Value,
      b.Title,
      b.Author,
      b.Isbn,
      b.PublisherId.Value,
      db.Publishers.Where(p => p.Id == b.PublisherId).Select(p => p.Name).Single(),
      b.SeriesId == null ? null : b.SeriesId.Value.Value,
      db.BookSeries.Where(s => s.Id == b.SeriesId).Select(s => s.Name).SingleOrDefault(),
      b.NumberInSeries,
      b.Price,
      b.Currency.Name,
      b.StockQuantity,
      b.PublisherStock,
      b.IsActive,
      b.IsVatable,
      b.ItemCode,
      withDescription ? b.Description : null,
      b.CoverId == null ? null : b.CoverId.Value.Value,
      b.Categories.Join(db.Categories, link => link.CategoryId, c => c.Id, (link, c) => c)
        .OrderBy(c => c.Name).Select(c => new CategoryNameDto(c.Id.Value, c.Name)).ToList(),
      db.BookSeries.Where(s => s.Id == b.SeriesId).SelectMany(s => s.Categories)
        .Join(db.Categories, link => link.CategoryId, c => c.Id, (link, c) => c)
        .OrderBy(c => c.Name).Select(c => new CategoryNameDto(c.Id.Value, c.Name)).ToList()));
}
