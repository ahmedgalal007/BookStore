namespace BookStore.Core.CustomerAggregate;

/// <summary>What kind of buyer the customer is to the tax authority.</summary>
public sealed class TaxpayerType : SmartEnum<TaxpayerType>
{
  /// <summary>A company, library or school with an Egyptian tax registration number.</summary>
  public static readonly TaxpayerType Business = new(nameof(Business), 1);

  /// <summary>Someone who lives in Egypt and buys for themselves.</summary>
  public static readonly TaxpayerType Person = new(nameof(Person), 2);

  /// <summary>A buyer in another country. Sales to them are exports.</summary>
  public static readonly TaxpayerType Foreigner = new(nameof(Foreigner), 3);

  private TaxpayerType(string name, int value) : base(name, value) { }
}
