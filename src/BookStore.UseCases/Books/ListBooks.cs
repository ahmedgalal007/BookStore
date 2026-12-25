namespace BookStore.UseCases.Books;

public record ListBooksQuery(BookFilter Filter, int Page, int PerPage) : IQuery<Result<PagedResult<BookDto>>>;

public class ListBooksHandler(IBookQueryService queries) : IQueryHandler<ListBooksQuery, Result<PagedResult<BookDto>>>
{
  public async ValueTask<Result<PagedResult<BookDto>>> Handle(ListBooksQuery query, CancellationToken ct) =>
    await queries.ListAsync(query.Filter, query.Page, query.PerPage, ct);
}
