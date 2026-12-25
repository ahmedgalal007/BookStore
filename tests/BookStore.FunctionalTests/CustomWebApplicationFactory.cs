using BookStore.Infrastructure.Data;

namespace BookStore.FunctionalTests;

/// <summary>
/// Runs the API against the given database. The schema and seed data are created by
/// the API's own startup code, so the real migrations are tested too.
/// </summary>
public class CustomWebApplicationFactory(DatabaseProvider provider, string connectionString)
  : WebApplicationFactory<Program>
{
  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("Database:Provider", provider.ToString());
    builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
    builder.UseSetting("ConnectionStrings:bookstore", connectionString);
  }
}
