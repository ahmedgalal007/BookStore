namespace BookStore.UseCases.Categories;

public interface ICategoryQueryService
{
  /// <summary>All categories by name.</summary>
  /// <param name="onlyForSale">Count only the books that are sold, and leave out categories without any.</param>
  /// <param name="ct">Stops the query.</param>
  Task<IReadOnlyList<CategoryDto>> ListAsync(bool onlyForSale, CancellationToken ct);
}
