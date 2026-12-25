using BookStore.UseCases.Activity;

namespace BookStore.Infrastructure.Activity;

/// <summary>A line of the staff's activity log. Lines are only ever added. See <see cref="ActivityDto"/>.</summary>
public class ActivityEntry
{
  public const int NameMaxLength = 50;
  public const int SubjectTextMaxLength = 300;

  public long Id { get; init; }
  public DateTime OccurredAtUtc { get; init; }
  public int StaffUserId { get; init; }
  public required string StaffName { get; init; }
  public required string Action { get; init; }
  public required string Subject { get; init; }
  public int? SubjectId { get; set; }
  public string SubjectText { get; set; } = "";
  public IReadOnlyList<ActivityDetail> Details { get; init; } = [];
}
