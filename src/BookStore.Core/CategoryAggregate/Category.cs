namespace BookStore.Core.CategoryAggregate;

/// <summary>What customers look for books by, such as novels or cookery. Books and series can be in several.</summary>
public class Category : EntityBase<Category, CategoryId>, IAggregateRoot
{
  public const int NameMaxLength = 100;

  /// <summary>The most categories that one book or series can be in.</summary>
  public const int MaxPerItem = 10;

  public string Name { get; private set; } = null!;

  private Category() { }

  public Category(string name) => Rename(name);

  public void Rename(string name) =>
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);
}
