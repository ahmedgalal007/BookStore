using BookStore.Core.CategoryAggregate;

namespace BookStore.UseCases.Categories;

internal static class CategoryLookup
{
  /// <summary>The categories with these IDs, or null when one of them doesn't exist.</summary>
  public static async Task<List<Category>?> FindAllAsync(this IReadRepository<Category> repository,
    IReadOnlyCollection<CategoryId> ids, CancellationToken ct)
  {
    if (ids.Count == 0) return [];

    var categories = await repository.ListAsync(new CategoriesByIdsSpec(ids), ct);
    return categories.Count == ids.Distinct().Count() ? categories : null;
  }
}
