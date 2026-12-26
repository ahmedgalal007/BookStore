using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Books;

public record CreateBookCommand(
  string Title,
  string? Author,
  string? Isbn,
  PublisherId PublisherId,
  BookSeriesId? SeriesId,
  int? NumberInSeries,
  decimal Price,
  Currency Currency,
  int StockQuantity,
  bool IsVatable = false,
  string? ItemCode = null,
  string? Description = null,
  IReadOnlyCollection<CategoryId>? CategoryIds = null) : ICommand<Result<BookId>>;

public class CreateBookHandler(
  IRepository<Book> books,
  IReadRepository<Publisher> publishers,
  IReadRepository<BookSeries> series,
  IReadRepository<Category> categories,
  IHtmlCleaner htmlCleaner,
  TimeProvider clock) : ICommandHandler<CreateBookCommand, Result<BookId>>
{
  public async ValueTask<Result<BookId>> Handle(CreateBookCommand command, CancellationToken ct)
  {
    if (await publishers.GetByIdAsync(command.PublisherId, ct) is null)
    {
      return BusinessRule.Broken("publisher.not_found", "The publisher doesn't exist.");
    }

    var book = new Book(command.Title, command.PublisherId, command.Price, command.Currency);
    book.SetDetails(command.Author, command.Isbn);

    var seriesResult = await book.SetSeriesAsync(command.SeriesId, command.NumberInSeries, series, ct);
    if (!seriesResult.IsSuccess) return seriesResult;

    var bookCategories = await categories.FindAllAsync(command.CategoryIds ?? [], ct);
    if (bookCategories is null) return CategoryErrors.NotFound();

    book.SetCategories(bookCategories);

    var taxResult = book.SetTax(command.IsVatable, command.ItemCode);
    if (!taxResult.IsSuccess) return taxResult;

    var descriptionResult = book.SetDescription(htmlCleaner.Clean(command.Description));
    if (!descriptionResult.IsSuccess) return descriptionResult;

    var stockResult = book.MoveStock(command.StockQuantity, StockReason.Opening, clock.GetUtcNow().UtcDateTime);
    if (!stockResult.IsSuccess) return stockResult;

    await books.AddAsync(book, ct);
    return book.Id;
  }
}
