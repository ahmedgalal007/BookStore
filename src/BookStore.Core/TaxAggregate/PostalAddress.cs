namespace BookStore.Core.TaxAggregate;

/// <summary>An address in the parts that the tax authority asks for.</summary>
public record PostalAddress(string Governorate, string City, string Street, string BuildingNumber)
{
  public const int PartMaxLength = 100;

  public bool IsComplete => Governorate.Length > 0 && City.Length > 0 && Street.Length > 0 && BuildingNumber.Length > 0;

  public static PostalAddress From(string? governorate, string? city, string? street, string? buildingNumber) =>
    new(Clean(governorate), Clean(city), Clean(street), Clean(buildingNumber));

  private static string Clean(string? part) => Guard.Against.StringTooLong(part?.Trim() ?? "", PartMaxLength);
}
