using BookStore.Core.CategoryAggregate;

namespace BookStore.Core.PublisherAggregate;

/// <summary>A series of books from one publisher, such as a trilogy or a collection.</summary>
public class BookSeries : EntityBase<BookSeries, BookSeriesId>, IAggregateRoot
{
  public const int NameMaxLength = 200;

  public string Name { get; private set; } = null!;
  public PublisherId PublisherId { get; private set; }

  private readonly List<CategoryLink> _categories = [];

  /// <summary>All books of the series are in these too.</summary>
  public IReadOnlyCollection<CategoryLink> Categories => _categories.AsReadOnly();

  private BookSeries() { }

  public BookSeries(PublisherId publisherId, string name)
  {
    PublisherId = publisherId;
    Rename(name);
  }

  public void Rename(string name) =>
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);

  public void SetCategories(IEnumerable<Category> categories) => CategoryLink.Replace(_categories, categories);
}
