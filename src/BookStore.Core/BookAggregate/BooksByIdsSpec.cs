namespace BookStore.Core.BookAggregate;

public class BooksByIdsSpec : Specification<Book>
{
  public BooksByIdsSpec(IEnumerable<BookId> bookIds)
  {
    var ids = bookIds.Distinct().ToList();
    Query.Where(book => ids.Contains(book.Id));
  }
}
