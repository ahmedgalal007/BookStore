namespace BookStore.Core.PublisherAggregate;

public class Publisher : EntityBase<Publisher, PublisherId>, IAggregateRoot
{
  public const int NameMaxLength = 200;

  public string Name { get; private set; } = null!;

  private Publisher() { }

  public Publisher(string name) => Rename(name);

  public void Rename(string name) =>
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);
}
