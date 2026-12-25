namespace BookStore.UseCases;

/// <summary>Turns business days into UTC times. The company's day starts at midnight in Cairo.</summary>
public static class BusinessCalendar
{
  private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

  /// <summary>The business day at the given time.</summary>
  public static DateOnly DayOf(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZone));

  public static DateTime StartOfDayUtc(DateOnly day)
  {
    var midnight = day.ToDateTime(TimeOnly.MinValue);

    // Egypt's summer time starts at midnight, so that day begins at 01:00.
    if (TimeZone.IsInvalidTime(midnight)) midnight = midnight.AddHours(1);

    return TimeZoneInfo.ConvertTimeToUtc(midnight, TimeZone);
  }
}
