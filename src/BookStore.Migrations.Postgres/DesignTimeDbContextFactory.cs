using BookStore.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookStore.Migrations.Postgres;

// Used only by the dotnet ef tool. Adding a migration doesn't connect to the database;
// for "database update", pass the real connection string with --connection.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
  private const string DesignTimeConnectionString =
    "Host=localhost;Database=bookstore;Username=postgres";

  public AppDbContext CreateDbContext(string[] args) =>
    new((DbContextOptions<AppDbContext>)new DbContextOptionsBuilder<AppDbContext>()
      .UseBookStoreDatabase(DatabaseProvider.Postgres, DesignTimeConnectionString)
      .Options);
}
