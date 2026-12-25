using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Books;

internal static class BookSeriesAssignment
{
  public static async Task<Result> SetSeriesAsync(this Book book, BookSeriesId? seriesId, int? numberInSeries,
    IReadRepository<BookSeries> repository, CancellationToken ct)
  {
    if (seriesId is null) return book.SetSeries(null, null);

    var series = await repository.GetByIdAsync(seriesId.Value, ct);
    return series is null
      ? BusinessRule.Broken("series.not_found", "The series doesn't exist.")
      : book.SetSeries(series, numberInSeries);
  }
}
