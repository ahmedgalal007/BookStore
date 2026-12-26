using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Infrastructure.Data;
using BookStore.UseCases;
using BookStore.UseCases.Activity;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookStore.Infrastructure.Activity;

/// <summary>
/// Writes what a member of staff does to the activity log. The log entry is added to the first changes that the
/// command saves, so the database keeps both or neither. A command that saves nothing leaves no entry.
/// </summary>
public class ActivityRecorder(TimeProvider clock) : SaveChangesInterceptor
{
  private readonly List<ActivityDetail> _notes = [];
  private (StaffAction Action, object Command, ActivityPersonDto Person)? _next;
  private ActivityEntry? _created;

  /// <summary>Adds something to the entry of the current command that its own record doesn't show.</summary>
  public void Note(ActivityDetail detail) => _notes.Add(detail);

  internal void Start(StaffAction action, object command, ActivityPersonDto person) => _next = (action, command, person);

  internal void Stop()
  {
    _next = null;
    _created = null;
    _notes.Clear();
  }

  /// <summary>Saves the entry of a command that created something, which has its ID only now.</summary>
  internal async Task SaveCreatedAsync(AppDbContext db, int subjectId, CancellationToken ct)
  {
    if (_created is not { } entry) return;

    entry.SubjectId = subjectId;
    entry.SubjectText = await GetTextAsync(db, entry.Subject, subjectId, ct);
    db.ActivityEntries.Add(entry);
    await db.SaveChangesAsync(ct);
  }

  public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
    InterceptionResult<int> result, CancellationToken cancellationToken = default)
  {
    if (_next is not { } next || eventData.Context is not AppDbContext db || !db.ChangeTracker.HasChanges())
    {
      return result;
    }

    // Later saves of the same command belong to the same entry.
    _next = null;

    var (action, command, person) = next;
    var subjectId = await action.FindSubjectIdAsync(command, db);
    var entry = new ActivityEntry
    {
      OccurredAtUtc = clock.GetUtcNow().UtcDateTime,
      StaffUserId = person.Id,
      StaffName = person.Name,
      Action = action.Name,
      Subject = action.Subject,
      SubjectId = subjectId,
      Details = [.. action.GetDetails(command, db), .. ActivityFields.GetChanges(db, action.Subject), .. _notes]
    };

    if (action.NeedsDetails && entry.Details.Count == 0) return result;

    if (action.GetCreatedId is not null)
    {
      _created = entry;
      return result;
    }

    entry.SubjectText = await GetTextAsync(db, action.Subject, subjectId, cancellationToken);
    db.ActivityEntries.Add(entry);
    return result;
  }

  private static async Task<string> GetTextAsync(AppDbContext db, string subject, int? id, CancellationToken ct)
  {
    if (subject == ActivitySubjects.ExchangeRate)
    {
      return db.ChangeTracker.Entries<ExchangeRate>()
        .Single(entry => entry.State is EntityState.Added or EntityState.Modified).Entity.Currency.Name;
    }

    if (id is not { } key) return "";

    return subject switch
    {
      ActivitySubjects.Order => DocumentNumber.ForOrder(key),
      ActivitySubjects.Invoice => DocumentNumber.ForInvoice(key),
      ActivitySubjects.PurchaseOrder => DocumentNumber.ForPurchaseOrder(key),
      ActivitySubjects.Book => (await db.Books.FindAsync([BookId.From(key)], ct))?.Title,
      ActivitySubjects.Publisher => (await db.Publishers.FindAsync([PublisherId.From(key)], ct))?.Name,
      ActivitySubjects.Category => (await db.Categories.FindAsync([CategoryId.From(key)], ct))?.Name,
      ActivitySubjects.Customer => (await db.Customers.FindAsync([CustomerId.From(key)], ct))?.Name,
      ActivitySubjects.Staff => (await db.Users.FindAsync([key], ct))?.Name,
      _ => null
    } ?? "";
  }
}
