namespace BookStore.UseCases.Categories;

/// <param name="OnlyForSale">What the storefront shows: see <see cref="ICategoryQueryService.ListAsync"/>.</param>
public record ListCategoriesQuery(bool OnlyForSale = false) : IQuery<Result<IReadOnlyList<CategoryDto>>>;

public class ListCategoriesHandler(ICategoryQueryService queries)
  : IQueryHandler<ListCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
  public async ValueTask<Result<IReadOnlyList<CategoryDto>>> Handle(ListCategoriesQuery query, CancellationToken ct) =>
    Result.Success(await queries.ListAsync(query.OnlyForSale, ct));
}
