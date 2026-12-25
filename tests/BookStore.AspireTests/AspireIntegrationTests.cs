namespace BookStore.AspireTests;

// Starts the whole system in Docker, as "dotnet run" on the Aspire host does.
public class AspireIntegrationTests
{
  [Theory]
  [InlineData("Postgres")]
  [InlineData("SqlServer")]
  public async Task AllAppsStart_AndAdminReadsDataThroughTheApi(string databaseProvider)
  {
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    timeout.CancelAfter(TimeSpan.FromMinutes(3));

    var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.BookStore_AspireHost>(
      [$"--Database:Provider={databaseProvider}", "--Database:PersistContainer=false"], timeout.Token);

    await using var app = await builder.BuildAsync(timeout.Token);
    await app.StartAsync(timeout.Token);

    foreach (var name in new[] { "web", "admin", "storefront" })
    {
      await app.ResourceNotifications.WaitForResourceHealthyAsync(name, timeout.Token);
    }

    using var admin = app.CreateHttpClient("admin");
    Assert.Contains("Ardalis", await admin.GetStringAsync("/contributors", timeout.Token));

    using var storefront = app.CreateHttpClient("storefront");
    Assert.Contains("dir=\"rtl\"", await storefront.GetStringAsync("/", timeout.Token));
  }
}
