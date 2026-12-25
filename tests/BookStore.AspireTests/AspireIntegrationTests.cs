using System.Text.RegularExpressions;

namespace BookStore.AspireTests;

// Starts the whole system in Docker, as "dotnet run" on the Aspire host does.
public class AspireIntegrationTests
{
  [Theory]
  [InlineData("Postgres")]
  [InlineData("SqlServer")]
  public async Task AllAppsStart_AndAdminReadsDataThroughTheApiAfterSignIn(string databaseProvider)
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

    // The sign-in cookie is only sent over HTTPS. The account is the one in the API's appsettings.Development.json.
    using var admin = app.CreateHttpClient("admin", "https");
    await SubmitAsync(admin, "/sign-in", new()
    {
      ["Input.Email"] = "admin@bookstore.local",
      ["Input.Password"] = "first-sign-in"
    }, timeout.Token);
    await SubmitAsync(admin, "/change-password", new()
    {
      ["Input.Current"] = "first-sign-in",
      ["Input.New"] = "my-own-password",
      ["Input.Repeated"] = "my-own-password"
    }, timeout.Token);
    Assert.Contains("Ardalis", await admin.GetStringAsync("/contributors", timeout.Token));

    using var storefront = app.CreateHttpClient("storefront");
    Assert.Contains("dir=\"rtl\"", await storefront.GetStringAsync("/", timeout.Token));
  }

  // Fills in a form as a browser does, with the hidden fields that the page put in it.
  private static async Task SubmitAsync(HttpClient client, string path, Dictionary<string, string> fields,
    CancellationToken ct)
  {
    var page = await client.GetStringAsync(path, ct);
    foreach (Match hidden in Regex.Matches(page, "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
    {
      fields[hidden.Groups[1].Value] = hidden.Groups[2].Value;
    }

    using var response = await client.PostAsync(path, new FormUrlEncodedContent(fields), ct);
    response.EnsureSuccessStatusCode();
    Assert.NotEqual(path, response.RequestMessage!.RequestUri!.AbsolutePath);
  }
}
