using System.Net.Http.Json;
using BookStore.Infrastructure.Data;
using BookStore.Web.Contributors;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class ContributorEndpointsOnPostgres(PostgresFixture fixture)
  : ContributorEndpoints(fixture, "Npgsql.EntityFrameworkCore.PostgreSQL"), IClassFixture<PostgresFixture>;

public class ContributorEndpointsOnSqlServer(SqlServerFixture fixture)
  : ContributorEndpoints(fixture, "Microsoft.EntityFrameworkCore.SqlServer"), IClassFixture<SqlServerFixture>;

public class ContributorEndpointsOnSqlite(SqliteFixture fixture)
  : ContributorEndpoints(fixture, "Microsoft.EntityFrameworkCore.Sqlite"), IClassFixture<SqliteFixture>;

public abstract class ContributorEndpoints(DatabaseFixture fixture, string efProviderName) : IAsyncLifetime
{
  private HttpClient _client = null!;

  public async ValueTask InitializeAsync() =>
    _client = await fixture.Factory.CreateAdministratorClientAsync(TestContext.Current.CancellationToken);

  public ValueTask DisposeAsync()
  {
    _client?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public void UsesTheConfiguredProvider()
  {
    using var scope = fixture.Factory.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ProviderName.ShouldBe(efProviderName);
  }

  [Fact]
  public async Task GetById_ReturnsSeedContributorGivenId1()
  {
    var result = await _client.GetAndDeserializeAsync<ContributorRecord>(GetContributorByIdRequest.BuildRoute(1));

    result.Id.ShouldBe(1);
    result.Name.ShouldBe(SeedData.Contributor1Name.Value);
  }

  [Fact]
  public async Task GetById_ReturnsNotFoundGivenId1000()
  {
    _ = await _client.GetAndEnsureNotFoundAsync(GetContributorByIdRequest.BuildRoute(1000));
  }

  [Fact]
  public async Task List_ReturnsSeedContributors()
  {
    var result = await _client.GetAndDeserializeAsync<ContributorListResponse>("/Contributors");

    result.TotalCount.ShouldBeGreaterThanOrEqualTo(SeedData.NUMBER_OF_CONTRIBUTORS);
    result.Items.ShouldContain(i => i.Name == SeedData.Contributor1Name.Value);
    result.Items.ShouldContain(i => i.Name == SeedData.Contributor2Name.Value);
  }

  [Fact]
  public async Task Create_StoresArabicText()
  {
    const string Name = "نجيب محفوظ";
    var cancellationToken = TestContext.Current.CancellationToken;

    var response = await _client.PostAsJsonAsync("/Contributors", new { name = Name }, cancellationToken);
    response.EnsureSuccessStatusCode();

    using var scope = fixture.Factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var names = await db.Contributors.Select(c => c.Name).ToListAsync(cancellationToken);
    names.ShouldContain(n => n.Value == Name);
  }
}
