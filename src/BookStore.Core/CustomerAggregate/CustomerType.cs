namespace BookStore.Core.CustomerAggregate;

public sealed class CustomerType : SmartEnum<CustomerType>
{
  public static readonly CustomerType Bookstore = new(nameof(Bookstore), 1);
  public static readonly CustomerType Library = new(nameof(Library), 2);
  public static readonly CustomerType Individual = new(nameof(Individual), 3);

  private CustomerType(string name, int value) : base(name, value) { }
}
