namespace BookStore.UseCases.Categories;

/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="BookCount">Books that are in it themselves or through their series.</param>
public record CategoryDto(int Id, string Name, int BookCount);

/// <summary>A category of a book or a series.</summary>
public record CategoryNameDto(int Id, string Name);
