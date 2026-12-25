using System.Collections.Concurrent;
using System.Net.Http.Json;
using BookStore.Core.Interfaces;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Eta;
using BookStore.Web.Auth;
using Microsoft.AspNetCore.TestHost;

namespace BookStore.FunctionalTests;

/// <summary>
/// Runs the API against the given database. The schema and seed data are created by
/// the API's own startup code, so the real migrations are tested too.
/// </summary>
public class CustomWebApplicationFactory(DatabaseProvider provider, string connectionString)
  : WebApplicationFactory<Program>
{
  public const string AdministratorEmail = "admin@example.com";
  public const string AdministratorPassword = "administrator-password";
  public const string StorefrontUrl = "https://shop.example.com";
  private const string FirstPassword = "first-administrator-password";

  /// <summary>Answers instead of the tax authority, which must never be called from tests.</summary>
  public FakeTaxAuthority TaxAuthority { get; } = new();

  private readonly SemaphoreSlim _firstSignIn = new(1, 1);
  private bool _hasOwnPassword;

  /// <summary>The emails that the API sent.</summary>
  public ConcurrentQueue<(string To, string Body)> Emails { get; } = new();

  /// <summary>The mail server refuses emails to these addresses.</summary>
  public ConcurrentDictionary<string, bool> RefusedAddresses { get; } = new();

  /// <summary>A client with every permission.</summary>
  public async Task<HttpClient> CreateAdministratorClientAsync(CancellationToken ct)
  {
    await _firstSignIn.WaitAsync(ct);
    try
    {
      if (!_hasOwnPassword)
      {
        using var first = await SignInAsync(AdministratorEmail, FirstPassword, ct);
        (await first.PostAsJsonAsync("/Auth/ChangePassword",
          new { currentPassword = FirstPassword, newPassword = AdministratorPassword }, ct)).EnsureSuccessStatusCode();
        _hasOwnPassword = true;
      }
    }
    finally
    {
      _firstSignIn.Release();
    }

    return await SignInAsync(AdministratorEmail, AdministratorPassword, ct);
  }

  public async Task<HttpClient> SignInAsync(string email, string password, CancellationToken ct)
  {
    var client = CreateClient();
    var response = await client.PostAsJsonAsync("/Auth/SignIn", new { email, password }, ct);
    response.EnsureSuccessStatusCode();
    var signedIn = await response.Content.ReadFromJsonAsync<SignInResponse>(ct);
    client.DefaultRequestHeaders.Authorization = new("Bearer", signedIn!.Token);
    return client;
  }

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("Database:Provider", provider.ToString());
    builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
    builder.UseSetting("ConnectionStrings:bookstore", connectionString);
    builder.UseSetting("FirstAdministrator:Email", AdministratorEmail);
    builder.UseSetting("FirstAdministrator:Password", FirstPassword);
    builder.UseSetting("Shop:ShippingFee", "50");
    builder.UseSetting("Shop:StorefrontUrl", StorefrontUrl);

    // Tests send the emails about orders themselves.
    builder.UseSetting("Shop:OrderEmailInterval", "1.00:00:00");
    builder.UseSetting("ElectronicInvoicing:ClientId", FakeTaxAuthority.ClientId);
    builder.UseSetting("ElectronicInvoicing:ClientSecret", FakeTaxAuthority.ClientSecret);
    builder.UseSetting("ElectronicInvoicing:CertificateFile", TaxAuthority.CertificateFile);
    builder.UseSetting("ElectronicInvoicing:CertificatePassword", FakeTaxAuthority.CertificatePassword);
    builder.UseSetting("ElectronicInvoicing:PointOfSale:ClientId", FakeTaxAuthority.PointOfSaleClientId);
    builder.UseSetting("ElectronicInvoicing:PointOfSale:ClientSecret", FakeTaxAuthority.ClientSecret);
    builder.UseSetting("ElectronicInvoicing:PointOfSale:SerialNumber", FakeTaxAuthority.PointOfSale);
    builder.UseSetting("ElectronicInvoicing:PointOfSale:PreSharedKey", FakeTaxAuthority.PreSharedKey);

    // Tests ask for the status themselves, so that nothing changes behind their back.
    builder.UseSetting("ElectronicInvoicing:StatusCheckInterval", "1.00:00:00");
    builder.ConfigureServices(services =>
      services.AddHttpClient(EtaClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => TaxAuthority));
    builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(new EmailRecorder(Emails, RefusedAddresses)));
  }

  private class EmailRecorder(ConcurrentQueue<(string To, string Body)> emails,
    ConcurrentDictionary<string, bool> refusedAddresses) : IEmailSender
  {
    public Task SendEmailAsync(string to, string from, string subject, string body, string? htmlBody = null)
    {
      if (refusedAddresses.ContainsKey(to)) throw new IOException("The mail server is down.");
      emails.Enqueue((to, body));
      return Task.CompletedTask;
    }
  }
}
