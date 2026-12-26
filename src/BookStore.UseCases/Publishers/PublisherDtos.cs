using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Publishers;

public record PublisherDto(int Id, string Name);

public record BookSeriesDto(int Id, string Name, int PublisherId, string PublisherName,
  IReadOnlyList<CategoryNameDto> Categories);
