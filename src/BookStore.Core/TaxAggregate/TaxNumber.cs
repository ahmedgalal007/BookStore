namespace BookStore.Core.TaxAggregate;

public static class TaxNumber
{
  /// <summary>The 9 digits on an Egyptian company's tax card.</summary>
  public static bool IsRegistrationNumber(string? text) => HasDigits(text, 9);

  /// <summary>The 14 digits on an Egyptian identity card.</summary>
  public static bool IsNationalId(string? text) => HasDigits(text, 14);

  private static bool HasDigits(string? text, int count) => text?.Length == count && text.All(char.IsAsciiDigit);
}
