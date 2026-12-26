using System.Globalization;
using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Staff;
using BookStore.UseCases.Activity;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace BookStore.Infrastructure.Activity;

/// <summary>
/// The fields whose changes the activity log shows. A field that isn't listed here never gets into it.
/// </summary>
internal static class ActivityFields
{
  private static readonly Dictionary<string, (Type Type, Field[] Fields)> _bySubject = new()
  {
    [ActivitySubjects.Book] = (typeof(Book),
    [
      new("Title", Of(nameof(Book.Title)), IsShownWhenAdded: false),
      new("Author", Of(nameof(Book.Author))),
      new("Isbn", Of(nameof(Book.Isbn))),
      new("Description", Of(nameof(Book.Description)), IsPrivate: true, IsShownWhenAdded: false),
      new("Price", values =>
        Money(values.GetValue<decimal>(nameof(Book.Price)), values.GetValue<Currency>(nameof(Book.Currency)))),
      new("Stock", Of(nameof(Book.StockQuantity))),
      new("LowStockLevel", Of(nameof(Book.LowStockLevel))),
      new("Series", Of(nameof(Book.SeriesId)), IsPrivate: true, IsShownWhenAdded: false),
      new("NumberInSeries", Of(nameof(Book.NumberInSeries))),
      new("BookIsSold", Of(nameof(Book.IsActive)), IsShownWhenAdded: false),
      new("IsVatable", Of(nameof(Book.IsVatable))),
      new("ItemCode", Of(nameof(Book.ItemCode)))
    ]),
    [ActivitySubjects.Publisher] = (typeof(Publisher),
    [
      new("Name", Of(nameof(Publisher.Name)), IsShownWhenAdded: false),
      new("SharePercent", Of(nameof(Publisher.SharePercent))),
      new("ShareBasis", Of(nameof(Publisher.ShareBasis))),
      new("PaymentDays", Of(nameof(Publisher.PaymentDays)))
    ]),
    [ActivitySubjects.Category] = (typeof(Category), [new("Name", Of(nameof(Category.Name)), IsShownWhenAdded: false)]),
    [ActivitySubjects.Customer] = (typeof(Customer),
    [
      new("Name", Of(nameof(Customer.Name)), IsShownWhenAdded: false),
      new("CustomerType", Of(nameof(Customer.Type))),
      new("DiscountPercent", Of(nameof(Customer.DiscountPercent))),
      new("Phone", Of(nameof(Customer.Phone)), IsPrivate: true, IsShownWhenAdded: false),
      new("Email", Of(nameof(Customer.Email)), IsPrivate: true, IsShownWhenAdded: false),
      new("Address", Of(nameof(Customer.Address)), IsPrivate: true, IsShownWhenAdded: false)
    ]),
    [ActivitySubjects.ExchangeRate] = (typeof(ExchangeRate), [new("RateToEgp", Of(nameof(ExchangeRate.RateToBase)))]),
    [ActivitySubjects.TaxSettings] = (typeof(TaxProfile),
    [
      new("ChargesVat", Of(nameof(TaxProfile.ChargesVat))),
      new("StandardRate", Of(nameof(TaxProfile.StandardRate))),
      new("IsShippingVatable", Of(nameof(TaxProfile.IsShippingVatable))),
      new("CompanyName", Of(nameof(TaxProfile.CompanyName))),
      new("TaxId_Business", Of(nameof(TaxProfile.RegistrationNumber))),
      new("BranchId", Of(nameof(TaxProfile.BranchId))),
      new("ActivityCode", Of(nameof(TaxProfile.ActivityCode))),
      new("BookItemCode", Of(nameof(TaxProfile.BookItemCode))),
      new("ShippingItemCode", Of(nameof(TaxProfile.ShippingItemCode))),
      new("NationalIdThreshold", Of(nameof(TaxProfile.NationalIdThreshold))),
      new("IssuesReceipts", values => values[nameof(TaxProfile.ReceiptsSinceUtc)] is not null)
    ]),
    [ActivitySubjects.Staff] = (typeof(StaffUser),
    [
      new("Name", Of(nameof(StaffUser.Name)), IsShownWhenAdded: false),
      new("Email", Of(nameof(StaffUser.Email))),
      new("AccountIsOn", Of(nameof(StaffUser.IsActive)), IsShownWhenAdded: false)
    ])
  };

  /// <summary>What the unsaved changes do to the subject.</summary>
  public static IEnumerable<ActivityDetail> GetChanges(AppDbContext db, string subject)
  {
    if (!_bySubject.TryGetValue(subject, out var known)) yield break;

    foreach (var entry in db.ChangeTracker.Entries().Where(entry => entry.Metadata.ClrType == known.Type))
    {
      var isNew = entry.State == EntityState.Added;
      if (!isNew && entry.State != EntityState.Modified) continue;

      foreach (var field in known.Fields)
      {
        var from = isNew ? null : ToText(field.Read(entry.OriginalValues));
        var to = ToText(field.Read(entry.CurrentValues));
        if (from == to || (isNew && (!field.IsShownWhenAdded || to is "false" or "0"))) continue;

        yield return field.IsPrivate ? new(field.Name, null, null) : new(field.Name, from, to);
      }
    }
  }

  public static string Money(decimal amount, Currency currency) => $"{ToText(amount)} {currency.Name}";

  private static Func<PropertyValues, object?> Of(string property) => values => values[property];

  private static string? ToText(object? value) => value switch
  {
    null or "" => null,
    bool isTrue => isTrue ? "true" : "false",
    decimal number => number.ToString("0.######", CultureInfo.InvariantCulture),
    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
    _ => value.ToString()
  };

  /// <param name="Name">Also the key of its text in Admin's resources.</param>
  /// <param name="Read">Its value.</param>
  /// <param name="IsPrivate">Record that it changed, but not its values, because they are personal, long or only an ID.</param>
  /// <param name="IsShownWhenAdded">False when it says nothing new about something that was just added.</param>
  private record Field(string Name, Func<PropertyValues, object?> Read, bool IsPrivate = false,
    bool IsShownWhenAdded = true);
}
