namespace BookStore.UseCases.Activity;

/// <summary>One thing that a member of staff did.</summary>
/// <param name="Id">Later actions have higher numbers.</param>
/// <param name="OccurredAtUtc">When it was saved.</param>
/// <param name="StaffId">Who did it.</param>
/// <param name="StaffName">Their name at that time.</param>
/// <param name="Action">What they did, such as "order.confirmed".</param>
/// <param name="Subject">One of <see cref="ActivitySubjects"/>.</param>
/// <param name="SubjectId">Null for the subjects that have no page of their own.</param>
/// <param name="SubjectText">The number or name that people know it by, at that time.</param>
/// <param name="Details">What changed, or what the action was about.</param>
public record ActivityDto(long Id, DateTime OccurredAtUtc, int StaffId, string StaffName, string Action, string Subject,
  int? SubjectId, string SubjectText, IReadOnlyList<ActivityDetail> Details);

/// <summary>A value that changed. Both values are null when only the fact that it changed is recorded.</summary>
/// <param name="Field">What it is, such as "Price".</param>
/// <param name="From">The old value, if there was one.</param>
/// <param name="To">The new value.</param>
public record ActivityDetail(string Field, string? From, string? To);

public record ActivityPersonDto(int Id, string Name);

public record ActivityFilter(int? StaffId, string? Subject, string? Search, DateOnly? From, DateOnly? To);

/// <summary>What actions are about.</summary>
public static class ActivitySubjects
{
  /// <summary>With its shipments and returns, so that an order's number finds all that happened to it.</summary>
  public const string Order = "Order";

  /// <summary>With its payments, and the documents for the tax authority.</summary>
  public const string Invoice = "Invoice";
  public const string Book = "Book";

  /// <summary>With its series, terms and payouts.</summary>
  public const string Publisher = "Publisher";
  public const string PurchaseOrder = "PurchaseOrder";
  public const string Category = "Category";
  public const string Customer = "Customer";
  public const string ExchangeRate = "ExchangeRate";
  public const string TaxSettings = "TaxSettings";
  public const string Staff = "Staff";

  public static readonly IReadOnlyList<string> All =
    [Order, Invoice, Book, Publisher, PurchaseOrder, Category, Customer, ExchangeRate, TaxSettings, Staff];
}
