using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Categories;

namespace BookStore.UseCases.Books;

/// <summary>Changes a book's details. Stock changes only through <see cref="AdjustStockCommand"/> and orders.</summary>
public record UpdateBookCommand(
  BookId BookId,
  string Title,
  string? Author,
  string? Isbn,
  BookSeriesId? SeriesId,
  int? NumberInSeries,
  decimal Price,
  Currency Currency,
  bool IsActive,
  bool IsVatable = false,
  string? ItemCode = null,
  string? Description = null,
  IReadOnlyCollection<CategoryId>? CategoryIds = null) : ICommand<Result>;

public class UpdateBookHandler(
  IRepository<Book> books,
  IReadRepository<BookSeries> series,
  IReadRepository<Category> categories,
  IHtmlCleaner htmlCleaner)
  : ICommandHandler<UpdateBookCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateBookCommand command, CancellationToken ct)
  {
    var book = await books.GetByIdAsync(command.BookId, ct);
    if (book is null) return Result.NotFound();

    var seriesResult = await book.SetSeriesAsync(command.SeriesId, command.NumberInSeries, series, ct);
    if (!seriesResult.IsSuccess) return seriesResult;

    var bookCategories = await categories.FindAllAsync(command.CategoryIds ?? [], ct);
    if (bookCategories is null) return CategoryErrors.NotFound();

    book.SetCategories(bookCategories);

    var taxResult = book.SetTax(command.IsVatable, command.ItemCode);
    if (!taxResult.IsSuccess) return taxResult;

    var descriptionResult = book.SetDescription(htmlCleaner.Clean(command.Description));
    if (!descriptionResult.IsSuccess) return descriptionResult;

    book.SetTitle(command.Title);
    book.SetDetails(command.Author, command.Isbn);
    book.SetPrice(command.Price, command.Currency);
    book.SetActive(command.IsActive);
    await books.SaveChangesAsync(ct);
    return Result.Success();
  }
}
