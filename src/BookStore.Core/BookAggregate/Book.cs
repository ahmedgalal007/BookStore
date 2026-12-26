using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;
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

  /// <summary>
  /// Copies in the distributor's warehouse that can still be sold. Confirming an order takes its copies out, although
  /// they stay on the shelf until they are shipped.
  /// </summary>
  public int StockQuantity { get; private set; }

  /// <summary>Copies that the publisher still has for the distributor. Null until the publisher told.</summary>
  public int? PublisherStock { get; private set; }

  /// <summary>When the publisher last told how many copies it has. Deliveries since then are subtracted.</summary>
  public DateTime? PublisherStockReportedAtUtc { get; private set; }

  /// <summary>The book is low when no more copies than this can be sold. Null for a book that nobody watches.</summary>
  public int? LowStockLevel { get; private set; }

  // Only the new ones: reading a book doesn't load its past movements.
  private readonly List<StockMovement> _newMovements = [];

  /// <summary>What happened to the stock since the book was read, to be saved with it.</summary>
  public IReadOnlyCollection<StockMovement> NewMovements => _newMovements.AsReadOnly();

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

  /// <summary>Adds copies to the warehouse, or removes them when the change is negative.</summary>
  public Result MoveStock(int change, StockReason reason, DateTime nowUtc, OrderId? orderId = null, string? note = null,
    PurchaseOrderId? purchaseOrderId = null)
  {
    if (change == 0) return Result.Success();

    var newQuantity = (long)StockQuantity + change;
    if (newQuantity < 0)
    {
      return BusinessRule.Broken("book.insufficient_stock",
        $"Only {StockQuantity} copies of \"{Title}\" are in stock.");
    }

    if (newQuantity > int.MaxValue) return StockTooLarge();

    StockQuantity = (int)newQuantity;
    _newMovements.Add(new(StockPlace.Warehouse, reason, change, StockQuantity, nowUtc, orderId, purchaseOrderId,
      note));
    return Result.Success();
  }

  /// <summary>Corrects the stock after someone counted the copies on the shelf.</summary>
  /// <param name="counted">All copies on the shelf, those of confirmed orders too.</param>
  /// <param name="reserved">The copies of confirmed orders that haven't been shipped.</param>
  /// <param name="nowUtc">The current time.</param>
  /// <param name="note">Why it differs, if known.</param>
  public Result CountStock(int counted, int reserved, DateTime nowUtc, string? note)
  {
    Guard.Against.Negative(counted);
    if (counted < reserved)
    {
      return BusinessRule.Broken("stock.fewer_than_reserved",
        $"Confirmed orders need {reserved} copies of \"{Title}\", more than were counted.");
    }

    return MoveStock(counted - reserved - StockQuantity, StockReason.Count, nowUtc, note: note);
  }

  /// <summary>Copies arrived from the publisher, so it has fewer of them now.</summary>
  public Result ReceiveFromPublisher(int quantity, DateTime nowUtc, string? note,
    PurchaseOrderId? purchaseOrderId = null)
  {
    Guard.Against.NegativeOrZero(quantity);
    var moved = MoveStock(quantity, StockReason.ReceivedFromPublisher, nowUtc, note: note,
      purchaseOrderId: purchaseOrderId);
    if (!moved.IsSuccess) return moved;

    // The publisher's own number can be old, so it may deliver more than it said it had.
    if (PublisherStock is { } atPublisher)
    {
      ChangePublisherStock(Math.Max(0, atPublisher - quantity), StockReason.ReceivedFromPublisher, nowUtc, note,
        purchaseOrderId);
    }

    return Result.Success();
  }

  /// <summary>Unsold copies went back to the publisher.</summary>
  public Result ReturnToPublisher(int quantity, DateTime nowUtc, string? note)
  {
    Guard.Against.NegativeOrZero(quantity);
    if (PublisherStock > int.MaxValue - quantity) return StockTooLarge();

    var moved = MoveStock(-quantity, StockReason.ReturnedToPublisher, nowUtc, note: note);
    if (!moved.IsSuccess) return moved;

    if (PublisherStock is { } atPublisher)
    {
      ChangePublisherStock(atPublisher + quantity, StockReason.ReturnedToPublisher, nowUtc, note);
    }

    return Result.Success();
  }

  /// <summary>The publisher told how many copies it has.</summary>
  public void ReportPublisherStock(int quantity, DateTime nowUtc, string? note)
  {
    ChangePublisherStock(Guard.Against.Negative(quantity), StockReason.PublisherReport, nowUtc, note);
    PublisherStockReportedAtUtc = nowUtc;
  }

  public void SetLowStockLevel(int? level) =>
    LowStockLevel = level is { } number ? Guard.Against.Negative(number) : null;

  private void ChangePublisherStock(int quantity, StockReason reason, DateTime nowUtc, string? note,
    PurchaseOrderId? purchaseOrderId = null)
  {
    var change = quantity - (PublisherStock ?? 0);
    PublisherStock = quantity;
    if (change == 0) return;

    _newMovements.Add(new(StockPlace.Publisher, reason, change, quantity, nowUtc, null, purchaseOrderId, note));
  }

  private static Result StockTooLarge() =>
    BusinessRule.Broken("book.stock_too_large", "The stock quantity is too large.");
}
