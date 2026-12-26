namespace BookStore.Storefront;

/// <summary>Staff type ISBNs freely, with or without hyphens. Search engines want the 13 digits.</summary>
public static class Isbn
{
  /// <summary>Returns the ISBN as 13 digits, or null when it isn't a valid ISBN.</summary>
  public static string? ToIsbn13(string? isbn)
  {
    if (isbn is null) return null;

    var characters = string.Concat(isbn.Where(c => char.IsAsciiLetterOrDigit(c) || char.IsDigit(c))
      .Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : char.ToUpperInvariant(c)));
    if (characters.StartsWith("ISBN", StringComparison.Ordinal)) characters = characters[4..];

    return characters.Length switch
    {
      13 when IsIsbn13(characters) => characters,
      10 when IsIsbn10(characters) => WithCheckDigit($"978{characters[..9]}"),
      _ => null
    };
  }

  private static bool IsIsbn13(string isbn) =>
    isbn.All(char.IsAsciiDigit)
    && (isbn.StartsWith("978", StringComparison.Ordinal) || isbn.StartsWith("979", StringComparison.Ordinal))
    && WithCheckDigit(isbn[..12]) == isbn;

  private static bool IsIsbn10(string isbn) =>
    isbn[..9].All(char.IsAsciiDigit)
    && (char.IsAsciiDigit(isbn[9]) || isbn[9] == 'X')
    && isbn.Select((c, i) => (10 - i) * (c == 'X' ? 10 : c - '0')).Sum() % 11 == 0;

  private static string WithCheckDigit(string first12)
  {
    var sum = first12.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
    return $"{first12}{(10 - sum % 10) % 10}";
  }
}
