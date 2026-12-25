using BookStore.Infrastructure.Data;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace BookStore.FunctionalTests;

public abstract class DatabaseFixture : IAsyncLifetime
{
  private CustomWebApplicationFactory? _factory;
  private string? _skipReason;

  public CustomWebApplicationFactory Factory
  {
    get
    {
      Assert.SkipWhen(_skipReason is not null, _skipReason ?? "");
      return _factory!;
    }
  }

  protected abstract DatabaseProvider Provider { get; }

  protected abstract Task<string> StartDatabaseAsync();

  protected abstract ValueTask StopDatabaseAsync();

  public async ValueTask InitializeAsync()
  {
    try
    {
      _factory = new CustomWebApplicationFactory(Provider, await StartDatabaseAsync());
    }
    catch (DockerUnavailableException ex) when (Environment.GetEnvironmentVariable("REQUIRE_DOCKER_TESTS") != "true")
    {
      _skipReason = $"Docker is unavailable, so {Provider} was not tested. " +
        $"Set REQUIRE_DOCKER_TESTS=true to make this a failure. {ex.Message}";
    }
  }

  public async ValueTask DisposeAsync()
  {
    if (_factory is not null)
    {
      await _factory.DisposeAsync();
      _factory.TaxAuthority.DeleteCertificate();
    }

    await StopDatabaseAsync();
    GC.SuppressFinalize(this);
  }
}

public abstract class ContainerFixture<TContainer> : DatabaseFixture
  where TContainer : IDatabaseContainer
{
  // One at a time: SQL Server can crash when several containers start on the same machine at once.
  private static readonly SemaphoreSlim _start = new(1, 1);

  private TContainer? _container;

  protected abstract TContainer Build();

  protected override async Task<string> StartDatabaseAsync()
  {
    await DockerEnvironment.EnsureLinuxContainersAvailableAsync();
    _container = Build();
    await _start.WaitAsync();
    try
    {
      await _container.StartAsync();
    }
    finally
    {
      _start.Release();
    }

    return _container.GetConnectionString();
  }

  protected override async ValueTask StopDatabaseAsync()
  {
    if (_container is not null)
    {
      await _container.DisposeAsync();
    }
  }
}

public class PostgresFixture : ContainerFixture<PostgreSqlContainer>
{
  protected override DatabaseProvider Provider => DatabaseProvider.Postgres;

  protected override PostgreSqlContainer Build() => new PostgreSqlBuilder("postgres:18").Build();
}

public class SqlServerFixture : ContainerFixture<MsSqlContainer>
{
  protected override DatabaseProvider Provider => DatabaseProvider.SqlServer;

  protected override MsSqlContainer Build() =>
    new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();
}

public class SqliteFixture : DatabaseFixture
{
  private readonly string _path = Path.Combine(Path.GetTempPath(), $"bookstore-tests-{Guid.NewGuid():N}.db");

  protected override DatabaseProvider Provider => DatabaseProvider.Sqlite;

  protected override Task<string> StartDatabaseAsync() =>
    Task.FromResult($"Data Source={_path};Pooling=False");

  protected override ValueTask StopDatabaseAsync()
  {
    File.Delete(_path);
    return ValueTask.CompletedTask;
  }
}
