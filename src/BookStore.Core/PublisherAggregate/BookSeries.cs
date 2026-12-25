namespace BookStore.Core.PublisherAggregate;

/// <summary>A series of books from one publisher, such as a trilogy or a collection.</summary>
public class BookSeries : EntityBase<BookSeries, BookSeriesId>, IAggregateRoot
{
  public const int NameMaxLength = 200;

  public string Name { get; private set; } = null!;
  public PublisherId PublisherId { get; private set; }

  private BookSeries() { }

  public BookSeries(PublisherId publisherId, string name)
  {
    PublisherId = publisherId;
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);
  }
}
