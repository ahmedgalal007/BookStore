using BookStore.Core.BookAggregate;

namespace BookStore.UseCases.Books;

public record GetBookQuery(BookId BookId) : IQuery<Result<BookDto>>;

public class GetBookHandler(IBookQueryService queries) : IQueryHandler<GetBookQuery, Result<BookDto>>
{
  public async ValueTask<Result<BookDto>> Handle(GetBookQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.BookId, ct) is { } book ? book : Result.NotFound();
}
