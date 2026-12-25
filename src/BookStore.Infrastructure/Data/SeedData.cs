using BookStore.Core.ContributorAggregate;

namespace BookStore.Infrastructure.Data;

public static class SeedData
{
  public const int NUMBER_OF_CONTRIBUTORS = 27; // including the 2 below
  public static readonly ContributorName Contributor1Name = ContributorName.From("Ardalis");
  public static readonly ContributorName Contributor2Name = ContributorName.From("Ilyana");

  public static async Task InitializeAsync(AppDbContext dbContext)
  {
    if (await dbContext.Contributors.AnyAsync()) return; // DB has been seeded

    await PopulateTestDataAsync(dbContext);
  }

  public static async Task PopulateTestDataAsync(AppDbContext dbContext)
  {
    // Saved one by one so that the generated ids follow this order on every database.
    var names = new[] { Contributor1Name, Contributor2Name }
      .Concat(Enumerable.Range(1, NUMBER_OF_CONTRIBUTORS - 2).Select(i => ContributorName.From($"Contributor {i}")));

    foreach (var name in names)
    {
      dbContext.Contributors.Add(new Contributor(name));
      await dbContext.SaveChangesAsync();
    }
  }
}
