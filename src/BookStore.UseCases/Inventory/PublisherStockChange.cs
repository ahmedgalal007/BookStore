using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Inventory;

internal static class PublisherStockChange
{
  /// <summary>Does the same to several books of one publisher, and saves all of them or none.</summary>
  public static async ValueTask<Result> ChangeStockAsync(this IRepository<Book> books, PublisherId publisherId,
    IReadOnlyCollection<BookQuantity> items, Func<Book, int, Result> change, CancellationToken ct)
  {
    if (items.Count == 0) return BusinessRule.Broken("stock.no_books", "There are no books in the list.");

    var booksById = (await books.ListAsync(new BooksByIdsSpec(items.Select(item => item.BookId)), ct))
      .ToDictionary(book => book.Id);
    if (booksById.Count != items.Count)
    {
      return items.All(item => booksById.ContainsKey(item.BookId))
        ? BusinessRule.Broken("stock.duplicate_book", "A book is in the list twice.")
        : BusinessRule.Broken("book.not_found", "One of the books doesn't exist.");
    }

    if (booksById.Values.Any(book => book.PublisherId != publisherId))
    {
      return BusinessRule.Broken("stock.book_of_other_publisher", "One of the books belongs to another publisher.");
    }

    foreach (var item in items)
    {
      var changed = change(booksById[item.BookId], item.Quantity);
      if (!changed.IsSuccess) return changed;
    }

    await books.SaveChangesAsync(ct);
    return Result.Success();
  }
}
