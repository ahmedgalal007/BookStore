using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Books;

public interface IBookQueryService
{
  Task<PagedResult<BookDto>> ListAsync(BookFilter filter, int page, int perPage, CancellationToken ct);
  Task<BookDto?> GetAsync(BookId bookId, CancellationToken ct);
  Task<byte[]?> GetCoverAsync(BookCoverId coverId, bool isSmall, CancellationToken ct);
}

/// <param name="Search">Part of the title, author or ISBN.</param>
/// <param name="PublisherId">Only this publisher's books.</param>
/// <param name="OnlyActive">Leave out books that are no longer sold.</param>
/// <param name="SeriesId">Only the books of this series, by their number in it.</param>
/// <param name="CategoryId">Only the books that are in this category, themselves or through their series.</param>
public record BookFilter(string? Search, PublisherId? PublisherId, bool OnlyActive, BookSeriesId? SeriesId = null,
  CategoryId? CategoryId = null);
