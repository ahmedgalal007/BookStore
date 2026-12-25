namespace BookStore.Infrastructure.Data;

public static class DatabaseProviderExtensions
{
  // Each provider needs its own migrations, so they live in separate assemblies.
  private const string PostgresMigrations = "BookStore.Migrations.Postgres";
  private const string SqlServerMigrations = "BookStore.Migrations.SqlServer";

  public static DbContextOptionsBuilder UseBookStoreDatabase(
    this DbContextOptionsBuilder options,
    DatabaseProvider provider,
    string connectionString) => provider switch
    {
      DatabaseProvider.Postgres => options.UseNpgsql(connectionString,
        o => o.MigrationsAssembly(PostgresMigrations)),
      DatabaseProvider.SqlServer => options.UseSqlServer(connectionString,
        o => o.MigrationsAssembly(SqlServerMigrations)),
      DatabaseProvider.Sqlite => options.UseSqlite(connectionString),
      _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.")
    };
}
