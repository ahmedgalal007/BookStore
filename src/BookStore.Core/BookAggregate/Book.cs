using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.Core.BookAggregate;

public class Book : EntityBase<Book, BookId>, IAggregateRoot
{
  public const int TitleMaxLength = 300;
  public const int AuthorMaxLength = 200;
  public const int IsbnMaxLength = 20;
  public const int DescriptionMaxLength = 20_000;

  public string Title { get; private set; } = null!;
  public string? Author { get; private set; }
  public string? Isbn { get; private set; }

  /// <summary>HTML for the book's page. Only cleaned HTML may get in here, because the storefront shows it as it is.</summary>
  public string? Description { get; private set; }

  /// <summary>Every picture has its own ID, so browsers can keep it forever.</summary>
  public BookCoverId? CoverId { get; private set; }

  public PublisherId PublisherId { get; private set; }
  public BookSeriesId? SeriesId { get; private set; }
  public int? NumberInSeries { get; private set; }
  public decimal Price { get; private set; }
  public Currency Currency { get; private set; } = Currency.Base;

  /// <summary>Copies that can still be sold. Confirming an order takes its copies out.</summary>
  public int StockQuantity { get; private set; }

  /// <summary>Books that are no longer sold are hidden from new orders, never deleted.</summary>
  public bool IsActive { get; private set; } = true;

  /// <summary>The law exempts books from VAT. True for what is sold beside them, such as stationery or toys.</summary>
  public bool IsVatable { get; private set; }

  /// <summary>See <see cref="TaxAggregate.ItemCode"/>. The company's code for books is used when this is empty.</summary>
  public string? ItemCode { get; private set; }

  private readonly List<CategoryLink> _categories = [];

  /// <summary>The book's own categories. It is also in those of its series.</summary>
  public IReadOnlyCollection<CategoryLink> Categories => _categories.AsReadOnly();

  private Book() { }

  public Book(string title, PublisherId publisherId, decimal price, Currency currency)
  {
    PublisherId = publisherId;
    SetTitle(title);
    SetPrice(price, currency);
  }

  public void SetTitle(string title) =>
    Title = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(title).Trim(), TitleMaxLength);

  public void SetDetails(string? author, string? isbn)
  {
    Author = string.IsNullOrWhiteSpace(author) ? null : Guard.Against.StringTooLong(author.Trim(), AuthorMaxLength);
    Isbn = string.IsNullOrWhiteSpace(isbn) ? null : Guard.Against.StringTooLong(isbn.Trim(), IsbnMaxLength);
  }

  public Result SetDescription(string? cleanHtml)
  {
    if (cleanHtml?.Length > DescriptionMaxLength)
    {
      return BusinessRule.Broken("book.description_too_long",
        $"The description's HTML is longer than {DescriptionMaxLength} characters.");
    }

    Description = string.IsNullOrWhiteSpace(cleanHtml) ? null : cleanHtml;
    return Result.Success();
  }

  public void SetCover(BookCover? cover) => CoverId = cover?.Id;

  public void SetPrice(decimal price, Currency currency)
  {
    Price = currency.Round(Guard.Against.Negative(price));
    Currency = currency;
  }

  public Result SetTax(bool isVatable, string? itemCode)
  {
    var code = string.IsNullOrWhiteSpace(itemCode) ? null : itemCode.Trim();
    if (code is not null && !TaxAggregate.ItemCode.IsValid(code)) return TaxErrors.WrongItemCode();

    IsVatable = isVatable;
    ItemCode = code;
    return Result.Success();
  }

  public void SetActive(bool isActive) => IsActive = isActive;

  public Result SetSeries(BookSeries? series, int? numberInSeries)
  {
    if (series is not null && series.PublisherId != PublisherId)
    {
      return BusinessRule.Broken("book.series_of_other_publisher", "The series belongs to another publisher.");
    }

    SeriesId = series?.Id;
    NumberInSeries = series is null ? null : numberInSeries;
    return Result.Success();
  }

  public void SetCategories(IEnumerable<Category> categories) => CategoryLink.Replace(_categories, categories);

  /// <summary>Adds copies to the stock, or removes them when the change is negative.</summary>
  public Result AdjustStock(int change)
  {
    var newQuantity = (long)StockQuantity + change;
    if (newQuantity < 0)
    {
      return BusinessRule.Broken("book.insufficient_stock",
        $"Only {StockQuantity} copies of \"{Title}\" are in stock.");
    }

    if (newQuantity > int.MaxValue)
    {
      return BusinessRule.Broken("book.stock_too_large", "The stock quantity is too large.");
    }

    StockQuantity = (int)newQuantity;
    return Result.Success();
  }
}
