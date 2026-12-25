namespace BookStore.Infrastructure.Data.Queries;

internal static class PagingExtensions
{
  public static async Task<UseCases.PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page,
    int perPage, CancellationToken ct)
  {
    var totalCount = await query.CountAsync(ct);
    var items = await query.Skip((page - 1) * perPage).Take(perPage).ToListAsync(ct);
    return new(items, page, perPage, totalCount, (int)Math.Ceiling(totalCount / (double)perPage));
  }
}
