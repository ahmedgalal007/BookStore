using BookStore.UseCases;
using BookStore.UseCases.Activity;

namespace BookStore.Infrastructure.Data.Queries;

public class ActivityQueryService(AppDbContext db) : IActivityQueryService
{
  public async Task<UseCases.PagedResult<ActivityDto>> ListAsync(ActivityFilter filter, int page, int perPage,
    CancellationToken ct)
  {
    var entries = db.ActivityEntries.AsNoTracking();
    if (filter.StaffId is { } staffId) entries = entries.Where(entry => entry.StaffUserId == staffId);
    if (!string.IsNullOrEmpty(filter.Subject)) entries = entries.Where(entry => entry.Subject == filter.Subject);
    if (!string.IsNullOrWhiteSpace(filter.Search))
    {
      var text = filter.Search.Trim().ToLower();
      entries = entries.Where(entry => entry.SubjectText.ToLower().Contains(text));
    }

    if (filter.From is { } from)
    {
      var start = BusinessCalendar.StartOfDayUtc(from);
      entries = entries.Where(entry => entry.OccurredAtUtc >= start);
    }

    if (filter.To is { } to)
    {
      var end = BusinessCalendar.StartOfDayUtc(to.AddDays(1));
      entries = entries.Where(entry => entry.OccurredAtUtc < end);
    }

    return await entries.OrderByDescending(entry => entry.Id)
      .Select(entry => new ActivityDto(entry.Id, entry.OccurredAtUtc, entry.StaffUserId, entry.StaffName, entry.Action,
        entry.Subject, entry.SubjectId, entry.SubjectText, entry.Details))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<IReadOnlyList<ActivityPersonDto>> ListPeopleAsync(CancellationToken ct) =>
    await db.Users.OrderBy(user => user.Name).ThenBy(user => user.Id)
      .Select(user => new ActivityPersonDto(user.Id, user.Name)).ToListAsync(ct);
}
