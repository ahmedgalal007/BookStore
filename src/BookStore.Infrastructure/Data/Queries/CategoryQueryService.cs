using BookStore.UseCases.Categories;

namespace BookStore.Infrastructure.Data.Queries;

public class CategoryQueryService(AppDbContext db) : ICategoryQueryService
{
  public async Task<IReadOnlyList<CategoryDto>> ListAsync(bool onlyForSale, CancellationToken ct)
  {
    var categories = await db.Categories.AsNoTracking()
      .OrderBy(c => c.Name).ThenBy(c => c.Id)
      .Select(c => new CategoryDto(c.Id.Value, c.Name, db.Books.Count(b => (b.IsActive || !onlyForSale)
        && (b.Categories.Any(link => link.CategoryId == c.Id)
          || db.BookSeries.Any(s => s.Id == b.SeriesId && s.Categories.Any(link => link.CategoryId == c.Id))))))
      .ToListAsync(ct);
    return onlyForSale ? categories.Where(c => c.BookCount > 0).ToList() : categories;
  }
}
