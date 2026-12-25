using BookStore.Core.TaxAggregate;

namespace BookStore.Core.CustomerAggregate;

/// <summary>What the tax authority needs to know about the buyer on an e-invoice.</summary>
public class CustomerTaxDetails
{
  public const string Egypt = "EG";
  public const int TaxIdMaxLength = 30;

  public TaxpayerType Type { get; private set; } = null!;

  /// <summary>A company's registration number, a person's national ID, or a foreign company's own VAT number.</summary>
  public string? TaxId { get; private set; }

  /// <summary>The two letters of ISO 3166.</summary>
  public string Country { get; private set; } = Egypt;
  public PostalAddress Address { get; private set; } = null!;

  private CustomerTaxDetails() { }

  public static Result<CustomerTaxDetails> Create(TaxpayerType type, string? taxId, string? country,
    PostalAddress address)
  {
    var id = string.IsNullOrWhiteSpace(taxId) ? null : Guard.Against.StringTooLong(taxId.Trim(), TaxIdMaxLength);
    var countryCode = string.IsNullOrWhiteSpace(country) ? Egypt : country.Trim().ToUpperInvariant();

    if (type == TaxpayerType.Business && !TaxNumber.IsRegistrationNumber(id))
    {
      return TaxErrors.WrongRegistrationNumber();
    }

    if (type == TaxpayerType.Person && id is not null && !TaxNumber.IsNationalId(id))
    {
      return BusinessRule.Broken("tax.wrong_national_id", "A national ID has 14 digits.");
    }

    if (countryCode.Length != 2 || !countryCode.All(char.IsAsciiLetterUpper)
      || (type == TaxpayerType.Foreigner) == (countryCode == Egypt))
    {
      return BusinessRule.Broken("tax.wrong_country", "Only a foreign buyer has a country other than EG.");
    }

    if (type != TaxpayerType.Person && !address.IsComplete)
    {
      return BusinessRule.Broken("tax.address_incomplete",
        "The governorate, city, street and building number are needed.");
    }

    return new CustomerTaxDetails { Type = type, TaxId = id, Country = countryCode, Address = address };
  }
}
