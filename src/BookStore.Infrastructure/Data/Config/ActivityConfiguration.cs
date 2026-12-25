using System.Text.Json;
using BookStore.Infrastructure.Activity;
using BookStore.Infrastructure.Staff;
using BookStore.UseCases.Activity;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace BookStore.Infrastructure.Data.Config;

public class ActivityEntryConfiguration : IEntityTypeConfiguration<ActivityEntry>
{
  public void Configure(EntityTypeBuilder<ActivityEntry> builder)
  {
    builder.Property(entry => entry.StaffName).HasMaxLength(StaffUser.NameMaxLength);
    builder.Property(entry => entry.Action).HasMaxLength(ActivityEntry.NameMaxLength);
    builder.Property(entry => entry.Subject).HasMaxLength(ActivityEntry.NameMaxLength);
    builder.Property(entry => entry.SubjectText).HasMaxLength(ActivityEntry.SubjectTextMaxLength);

    // Entries never change, so there is nothing to compare.
    builder.Property(entry => entry.Details).HasConversion(
      details => JsonSerializer.Serialize(details, JsonSerializerOptions.Default),
      json => JsonSerializer.Deserialize<List<ActivityDetail>>(json, JsonSerializerOptions.Default)!,
      new ValueComparer<IReadOnlyList<ActivityDetail>>((a, b) => ReferenceEquals(a, b), _ => 0, details => details));

    builder.HasIndex(entry => entry.OccurredAtUtc);
    builder.HasIndex(entry => new { entry.Subject, entry.SubjectId });
    builder.HasOne<StaffUser>().WithMany().HasForeignKey(entry => entry.StaffUserId)
      .OnDelete(DeleteBehavior.Restrict);
  }
}
