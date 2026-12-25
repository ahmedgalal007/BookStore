using BookStore.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookStore.Migrations.SqlServer;

// Used only by the dotnet ef tool. Adding a migration doesn't connect to the database;
// for "database update", pass the real connection string with --connection.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
  private const string DesignTimeConnectionString =
    "Server=localhost;Database=bookstore;Trusted_Connection=True;TrustServerCertificate=True";

  public AppDbContext CreateDbContext(string[] args) =>
    new((DbContextOptions<AppDbContext>)new DbContextOptionsBuilder<AppDbContext>()
      .UseBookStoreDatabase(DatabaseProvider.SqlServer, DesignTimeConnectionString)
      .Options);
}
