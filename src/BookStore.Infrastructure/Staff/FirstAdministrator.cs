using BookStore.Infrastructure.Data;
using BookStore.UseCases.Staff;
using Microsoft.Extensions.DependencyInjection;

namespace BookStore.Infrastructure.Staff;

/// <summary>
/// Creates the first account from the FirstAdministrator settings, because only an administrator can create accounts.
/// It does nothing once any account exists.
/// </summary>
public static class FirstAdministrator
{
  public static async Task CreateIfNoStaffAsync(IServiceProvider services, IConfiguration configuration,
    ILogger logger, CancellationToken ct = default)
  {
    var settings = configuration.GetSection("FirstAdministrator");
    var (email, password) = (settings["Email"], settings["Password"]);
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
    if (await services.GetRequiredService<AppDbContext>().Users.AnyAsync(ct)) return;

    var result = await services.GetRequiredService<IStaffAccounts>()
      .CreateAsync(email, email, [StaffRole.Administrator.Name], new Secret(password), ct);
    if (!result.IsSuccess)
    {
      throw new InvalidOperationException(
        $"The FirstAdministrator settings can't be used: {result.ValidationErrors.First().ErrorMessage}");
    }

    logger.LogInformation("Created the first administrator from the settings");
  }
}
