using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;

namespace BookStore.UseCases.Shop;

/// <summary>A book's picture. Its ID can't be guessed, and it is meant for the public anyway.</summary>
public record GetShopCoverQuery(BookCoverId CoverId, bool IsSmall) : IQuery<Result<byte[]>>;

public class GetShopCoverHandler(IBookQueryService queries) : IQueryHandler<GetShopCoverQuery, Result<byte[]>>
{
  public async ValueTask<Result<byte[]>> Handle(GetShopCoverQuery query, CancellationToken ct) =>
    await queries.GetCoverAsync(query.CoverId, query.IsSmall, ct) is { } picture ? picture : Result.NotFound();
}
