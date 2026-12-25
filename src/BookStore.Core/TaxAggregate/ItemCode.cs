namespace BookStore.Core.TaxAggregate;

/// <summary>
/// The code of a product at the tax authority. The company registers its own codes there, as
/// EG-(registration number)-(code), or uses the product's international GS1 barcode number.
/// </summary>
public static class ItemCode
{
  public const int MaxLength = 100;

  public static bool IsOwnCode(string code) => code.StartsWith("EG-", StringComparison.Ordinal);

  public static bool IsValid(string code) =>
    code.Length <= MaxLength && (IsOwnCode(code) ? IsValidOwnCode(code) : IsBarcodeNumber(code));

  private static bool IsValidOwnCode(string code)
  {
    var parts = code.Split('-', 3);
    return parts.Length == 3 && TaxNumber.IsRegistrationNumber(parts[1]) && parts[2].Length > 0
      && !code.Any(char.IsWhiteSpace);
  }

  private static bool IsBarcodeNumber(string code) =>
    code.Length is 8 or 12 or 13 or 14 && code.All(char.IsAsciiDigit);
}
