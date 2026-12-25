namespace BookStore.UseCases.Books;

/// <param name="Description">HTML. Lists leave it out: it is null there.</param>
public record BookDto(
  int Id,
  string Title,
  string? Author,
  string? Isbn,
  int PublisherId,
  string PublisherName,
  int? SeriesId,
  string? SeriesName,
  int? NumberInSeries,
  decimal Price,
  string Currency,
  int StockQuantity,
  bool IsActive,
  bool IsVatable,
  string? ItemCode,
  string? Description,
  Guid? CoverId);
