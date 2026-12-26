using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Tax;

namespace BookStore.UseCases.Shop;

/// <summary>What the books in a cart cost now, and whether they can be ordered.</summary>
/// <param name="CustomerId">For the customer's discount. Null for a visitor.</param>
/// <param name="Currency">The currency to pay in.</param>
/// <param name="Items">The books, each once.</param>
public record GetQuoteQuery(CustomerId? CustomerId, Currency Currency, IReadOnlyList<BookQuantity> Items)
  : IQuery<Result<QuoteDto>>;

/// <param name="Subtotal">The books after the discount and before VAT. Lines without a price are left out.</param>
/// <param name="Vat">On the books and the shipping, by the same rules as <see cref="Order.ApplyVat"/>.</param>
public record QuoteDto(
  string Currency,
  decimal DiscountPercent,
  IReadOnlyList<QuoteLineDto> Lines,
  decimal Subtotal,
  decimal ShippingFee,
  decimal Vat,
  decimal Total);

/// <param name="Title">Null when the book doesn't exist.</param>
/// <param name="Problem">Why the line can't be ordered, as the code of a broken business rule.</param>
/// <param name="AvailableQuantity">Only given when it is less than the customer wants.</param>
public record QuoteLineDto(int BookId, string? Title, int Quantity, decimal? UnitPrice, decimal? Total,
  string? Problem, int? AvailableQuantity, Guid? CoverId);

public class GetQuoteHandler(
  IReadRepository<Book> books,
  IReadRepository<Customer> customers,
  IReadRepository<ExchangeRate> rates,
  IReadRepository<TaxProfile> taxProfiles,
  ShopSettings settings) : IQueryHandler<GetQuoteQuery, Result<QuoteDto>>
{
  public async ValueTask<Result<QuoteDto>> Handle(GetQuoteQuery query, CancellationToken ct)
  {
    var customer = query.CustomerId is { } id ? await customers.GetByIdAsync(id, ct) : null;
    var discount = customer?.DiscountPercent ?? 0;

    var converter = new CurrencyConverter(await rates.ListAsync(ct));
    var shippingFee = converter.Convert(settings.ShippingFee, Currency.Base, query.Currency);
    if (!shippingFee.IsSuccess) return Result.Invalid(shippingFee.ValidationErrors);

    var booksById = (await books.ListAsync(new BooksByIdsSpec(query.Items.Select(item => item.BookId)), ct))
      .ToDictionary(book => book.Id);
    var lines = query.Items
      .Select(item => GetLine(item, booksById.GetValueOrDefault(item.BookId), query.Currency, discount, converter))
      .ToList();

    var subtotal = lines.Sum(line => line.Total ?? 0);
    var vatRules = (await taxProfiles.GetOrDefaultAsync(ct)).RulesFor(customer);
    var vat = GetVat(shippingFee.Value, vatRules.IsShippingVatable)
      + lines.Sum(line => line.Total is { } total ? GetVat(total, booksById[BookId.From(line.BookId)].IsVatable) : 0);

    return new QuoteDto(query.Currency.Name, discount, lines, subtotal, shippingFee.Value, vat,
      subtotal + shippingFee.Value + vat);

    decimal GetVat(decimal amount, bool isVatable) =>
      Order.GetVat(query.Currency, amount, vatRules.For(isVatable).Rate);
  }

  private static QuoteLineDto GetLine(BookQuantity item, Book? book, Currency currency, decimal discount,
    CurrencyConverter converter)
  {
    if (book is null) return Unavailable("book.not_found");
    if (!book.IsActive) return Unavailable("order.book_not_sold");

    var price = converter.Convert(book.Price, book.Currency, currency);
    if (!price.IsSuccess) return Unavailable("currency.no_rate");

    var isShort = item.Quantity > book.StockQuantity;
    return new QuoteLineDto(item.BookId.Value, book.Title, item.Quantity, price.Value,
      Order.GetLineTotal(currency, price.Value, item.Quantity, discount),
      isShort ? "book.insufficient_stock" : null,
      isShort ? book.StockQuantity : null, book.CoverId?.Value);

    QuoteLineDto Unavailable(string problem) =>
      new(item.BookId.Value, book?.Title, item.Quantity, null, null, problem, null, book?.CoverId?.Value);
  }
}
