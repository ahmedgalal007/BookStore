namespace BookStore.UseCases.Books;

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
  string? ItemCode);
