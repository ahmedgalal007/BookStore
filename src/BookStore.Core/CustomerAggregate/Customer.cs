namespace BookStore.Core.CustomerAggregate;

/// <summary>A bookstore, library or person who buys from the distributor.</summary>
public class Customer : EntityBase<Customer, CustomerId>, IAggregateRoot
{
  public const int NameMaxLength = 200;
  public const int PhoneMaxLength = 30;
  public const int EmailMaxLength = 254;
  public const int AddressMaxLength = 500;

  public string Name { get; private set; } = null!;
  public CustomerType Type { get; private set; } = null!;
  public string? Phone { get; private set; }
  public string? Email { get; private set; }
  public string? Address { get; private set; }

  /// <summary>The trade discount that new orders of this customer start with.</summary>
  public decimal DiscountPercent { get; private set; }

  /// <summary>Null until someone fills them in. E-invoices to companies and foreign buyers need them.</summary>
  public CustomerTaxDetails? TaxDetails { get; private set; }

  /// <summary>Null when it isn't known. Someone without tax details is a person if their type says so.</summary>
  public TaxpayerType? TaxpayerType =>
    TaxDetails?.Type ?? (Type == CustomerType.Individual ? TaxpayerType.Person : null);

  private Customer() { }

  public Customer(string name, CustomerType type) => Update(name, type, null, null, null, 0);

  public void Update(string name, CustomerType type, string? phone, string? email, string? address,
    decimal discountPercent)
  {
    Name = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(name).Trim(), NameMaxLength);
    Type = type;
    Phone = Clean(phone, PhoneMaxLength);
    Email = Clean(email, EmailMaxLength);
    Address = Clean(address, AddressMaxLength);
    DiscountPercent = Guard.Against.OutOfRange(discountPercent, nameof(discountPercent), 0, 100);
  }

  /// <summary>What customers can change by themselves. The type and discount are up to the distributor.</summary>
  public void UpdateContact(string name, string? phone, string? address) =>
    Update(name, Type, phone, Email, address, DiscountPercent);

  public void SetTaxDetails(CustomerTaxDetails? details) => TaxDetails = details;

  private static string? Clean(string? text, int maxLength) =>
    string.IsNullOrWhiteSpace(text) ? null : Guard.Against.StringTooLong(text.Trim(), maxLength);
}
