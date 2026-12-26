using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Books;

/// <param name="Description">HTML. Lists leave it out: it is null there.</param>
/// <param name="Categories">The book's own.</param>
/// <param name="SeriesCategories">Those of its series, which the book is in too.</param>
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
  int? PublisherStock,
  bool IsActive,
  bool IsVatable,
  string? ItemCode,
  string? Description,
  Guid? CoverId,
  IReadOnlyList<CategoryNameDto> Categories,
  IReadOnlyList<CategoryNameDto> SeriesCategories);
