using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Shop;

/// <summary>What the public may know about a book. The size of the stock is not for competitors to see.</summary>
/// <param name="Description">HTML that is safe to show. Lists leave it out: it is null there.</param>
/// <param name="Price">In the asked currency, or null when there is no exchange rate for it.</param>
/// <param name="Categories">The book's own and those of its series, by name.</param>
public record ShopBookDto(
  int Id,
  string Title,
  string? Author,
  string? Isbn,
  int PublisherId,
  string PublisherName,
  int? SeriesId,
  string? SeriesName,
  int? NumberInSeries,
  decimal? Price,
  string Currency,
  bool IsInStock,
  string? Description,
  Guid? CoverId,
  IReadOnlyList<CategoryNameDto> Categories)
{
  public static ShopBookDto Create(BookDto book, Currency currency, CurrencyConverter converter)
  {
    var price = converter.Convert(book.Price, Core.CurrencyAggregate.Currency.FromName(book.Currency), currency);
    return new(book.Id, book.Title, book.Author, book.Isbn, book.PublisherId, book.PublisherName, book.SeriesId,
      book.SeriesName, book.NumberInSeries, price.IsSuccess ? price.Value : null, currency.Name,
      book.StockQuantity > 0, book.Description, book.CoverId,
      [.. book.Categories.Union(book.SeriesCategories).OrderBy(category => category.Name)]);
  }
}

public record ListShopBooksQuery(BookFilter Filter, Currency Currency, int Page, int PerPage)
  : IQuery<Result<PagedResult<ShopBookDto>>>;

public class ListShopBooksHandler(IBookQueryService queries, IReadRepository<ExchangeRate> rates)
  : IQueryHandler<ListShopBooksQuery, Result<PagedResult<ShopBookDto>>>
{
  public async ValueTask<Result<PagedResult<ShopBookDto>>> Handle(ListShopBooksQuery query, CancellationToken ct)
  {
    var books = await queries.ListAsync(query.Filter with { OnlyActive = true }, query.Page, query.PerPage, ct);
    var converter = new CurrencyConverter(await rates.ListAsync(ct));
    return new PagedResult<ShopBookDto>(
      books.Items.Select(book => ShopBookDto.Create(book, query.Currency, converter)).ToList(),
      books.Page, books.PerPage, books.TotalCount, books.TotalPages);
  }
}

public record GetShopBookQuery(BookId BookId, Currency Currency) : IQuery<Result<ShopBookDto>>;

public class GetShopBookHandler(IBookQueryService queries, IReadRepository<ExchangeRate> rates)
  : IQueryHandler<GetShopBookQuery, Result<ShopBookDto>>
{
  public async ValueTask<Result<ShopBookDto>> Handle(GetShopBookQuery query, CancellationToken ct)
  {
    var book = await queries.GetAsync(query.BookId, ct);
    if (book is not { IsActive: true }) return Result.NotFound();

    return ShopBookDto.Create(book, query.Currency, new CurrencyConverter(await rates.ListAsync(ct)));
  }
}
