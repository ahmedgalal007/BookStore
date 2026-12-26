using System.Globalization;

namespace BookStore.Admin;

/// <summary>Numbers and times look the same in Arabic and English, so people can compare them.</summary>
public static class Display
{
  private static readonly TimeZoneInfo _cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

  public static DateTime Today => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _cairo).Date;

  public static string Money(decimal amount, string currency) =>
    $"{amount.ToString("#,##0.00#", CultureInfo.InvariantCulture)} {currency}";

  public static string Number(decimal number) => number.ToString("#,##0.######", CultureInfo.InvariantCulture);

  /// <summary>Where Admin serves a book's picture. See <see cref="Api.CoverApi"/>.</summary>
  public static string CoverUrl(Guid coverId, bool isSmall = false) =>
    $"/covers/{coverId}{(isSmall ? "?small=true" : "")}";

  public static string Date(DateTime utc) =>
    TimeZoneInfo.ConvertTimeFromUtc(utc, _cairo).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

  public static string Time(DateTime utc) =>
    TimeZoneInfo.ConvertTimeFromUtc(utc, _cairo).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
