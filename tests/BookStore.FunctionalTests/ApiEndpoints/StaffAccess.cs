using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Staff;
using BookStore.Web.Auth;
using BookStore.Web.Extensions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class StaffAccessOnPostgres(PostgresFixture fixture) : StaffAccess(fixture), IClassFixture<PostgresFixture>;

public class StaffAccessOnSqlServer(SqlServerFixture fixture) : StaffAccess(fixture), IClassFixture<SqlServerFixture>;

public class StaffAccessOnSqlite(SqliteFixture fixture) : StaffAccess(fixture), IClassFixture<SqliteFixture>;

/// <summary>Who can sign in to the API, and what each role can do there.</summary>
public abstract class StaffAccess(DatabaseFixture fixture) : IAsyncLifetime
{
  private const string TemporaryPassword = "temporary-password";
  private const string OwnPassword = "my-own-password";

  private HttpClient _admin = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync() => _admin = await fixture.Factory.CreateAdministratorClientAsync(_ct);

  public ValueTask DisposeAsync()
  {
    _admin?.Dispose();
    return ValueTask.CompletedTask;
  }

  // What visitors of the storefront need. Everything else asks for an account.
  private static readonly string[] _publicRoutes = ["/Auth/SignIn", "/Shop/Currencies", "/Shop/Categories", "/Shop/Books",
    "/Shop/Books/{Id:int:min(1)}", "/Shop/Covers/{Id:guid}", "/Shop/Quote", "/Shop/Auth/Register", "/Shop/Auth/SignIn",
    "/Shop/Auth/ForgotPassword", "/Shop/Auth/ResetPassword"];

  [Fact]
  public async Task OnlySignInAndTheShopWorkWithoutAnAccount()
  {
    using var anonymous = fixture.Factory.CreateClient();
    var endpoints = fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
      .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
        .Select(method => (Method: method, Route: "/" + e.RoutePattern.RawText!.TrimStart('/'))))
      .Where(e => !_publicRoutes.Contains(e.Route))
      .ToList();
    endpoints.Count.ShouldBeGreaterThan(40);

    foreach (var (method, route) in endpoints)
    {
      var url = route.Replace("{Currency}", "USD").Replace("{Id:int:min(1)}", "1").Replace("{ContributorId:int}", "1");
      url.ShouldNotContain("{");
      var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), _ct);
      response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"{method} {route}");
    }
  }

  [Theory]
  [InlineData("Manager", "/Orders /Invoices /Sales/Report /Publishers/Balances", "/Books /Customers /Orders /Invoices/1/Payments", "/Staff")]
  [InlineData("CatalogEditor", "/Orders /Books", "/Books /Publishers", "/Invoices /Sales/Report /Publishers/Balances /Staff")]
  [InlineData("Sales", "/Orders /Invoices /Returns", "/Customers /Orders /Orders/1/Returns", "/Sales/Report /Publishers/Balances /Staff")]
  [InlineData("Warehouse", "/Orders /Shipments /Returns /PurchaseOrders", "/Books/1/StockAdjustments /PurchaseOrders /PurchaseOrders/1/Deliveries /Shipments/1/Ship /Returns/1/Receive", "/Invoices /Sales/Report /Publishers/Balances /Staff")]
  [InlineData("Accountant", "/Orders /Invoices /Sales/Report /Publishers/Balances", "/Invoices/1/Payments /Invoices/1/Refunds /Publishers/1/Payouts", "/Staff")]
  public async Task EachRoleReachesOnlyItsOwnWork(string role, string canRead, string canPost, string cannotRead)
  {
    using var client = await CreateSignedInAsync(role);
    string[] posts = ["/Books", "/Publishers", "/Books/1/StockAdjustments", "/PurchaseOrders", "/PurchaseOrders/1/Deliveries", "/Customers", "/Orders",
      "/Shipments/1/Ship", "/Orders/1/Returns", "/Returns/1/Receive", "/Invoices/1/Payments", "/Invoices/1/Refunds",
      "/Publishers/1/Payouts", "/Staff"];

    foreach (var url in canRead.Split(' '))
      (await client.GetAsync(WithDates(url), _ct)).StatusCode.ShouldBe(HttpStatusCode.OK, url);
    foreach (var url in cannotRead.Split(' '))
      (await client.GetAsync(WithDates(url), _ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden, url);

    // An empty body changes nothing: whoever may do it gets a 400 instead of a 403.
    foreach (var url in posts)
    {
      var status = (await client.PostAsJsonAsync(url, new { }, _ct)).StatusCode;
      if (canPost.Split(' ').Contains(url)) status.ShouldBe(HttpStatusCode.BadRequest, url);
      else if (role != "Manager") status.ShouldBe(HttpStatusCode.Forbidden, url);
    }
  }

  [Fact]
  public async Task ATemporaryPasswordGivesNoAccessUntilItIsReplaced()
  {
    var (_, email) = await CreateStaffAsync("Sales");
    using var client = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);

    var session = await client.GetFromJsonAsync<CurrentStaffDto>("/Auth/Session", _ct);
    session!.MustChangePassword.ShouldBeTrue();
    session.Permissions.ShouldBeEmpty();
    (await client.GetAsync("/Orders", _ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    (await ErrorAsync(await ChangePasswordAsync(client, TemporaryPassword, TemporaryPassword))).ShouldBe("staff.same_password");
    (await ErrorAsync(await ChangePasswordAsync(client, "not-the-password", OwnPassword))).ShouldBe("staff.wrong_password");
    (await ErrorAsync(await ChangePasswordAsync(client, TemporaryPassword, "short"))).ShouldBe("staff.weak_password");
    (await client.GetAsync("/Orders", _ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    (await ChangePasswordAsync(client, TemporaryPassword, OwnPassword)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await client.GetAsync("/Orders", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  [Fact]
  public async Task FiveWrongPasswordsLockTheAccountUntilItIsReset()
  {
    var (id, email) = await CreateStaffAsync("Sales");
    for (var i = 0; i < 5; i++) (await SignInErrorAsync(email, "wrong-password")).ShouldBe("auth.wrong_credentials");

    (await SignInErrorAsync(email, TemporaryPassword)).ShouldBe("auth.wrong_credentials");

    await ResetPasswordAsync(id);
    using var client = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);
  }

  [Fact]
  public async Task AnUnknownEmailGetsTheSameAnswerAsAWrongPassword() =>
    (await SignInErrorAsync("nobody@example.com", "wrong-password")).ShouldBe("auth.wrong_credentials");

  [Fact]
  public async Task TurningAnAccountOffOrChangingItsRolesWorksAtOnce()
  {
    var (id, email) = await CreateStaffAsync("Sales");
    using var client = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);
    (await ChangePasswordAsync(client, TemporaryPassword, OwnPassword)).EnsureSuccessStatusCode();
    (await client.GetAsync("/Invoices", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    await UpdateAsync(id, email, ["Warehouse"], isActive: true);
    (await client.GetAsync("/Invoices", _ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await client.GetAsync("/Shipments", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    await UpdateAsync(id, email, ["Warehouse"], isActive: false);
    (await client.GetAsync("/Shipments", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await SignInErrorAsync(email, OwnPassword)).ShouldBe("auth.wrong_credentials");

    // The old session stays dead when the account is turned on again.
    await UpdateAsync(id, email, ["Warehouse"], isActive: true);
    (await client.GetAsync("/Shipments", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task SigningOutAndNewPasswordsEndSessions()
  {
    var (id, email) = await CreateStaffAsync("Sales");
    using var first = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);
    using var second = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);

    (await ChangePasswordAsync(second, TemporaryPassword, OwnPassword)).EnsureSuccessStatusCode();
    (await first.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await second.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    using var third = await fixture.Factory.SignInAsync(email, OwnPassword, _ct);
    (await third.PostAsync("/Auth/SignOut", null, _ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    (await third.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    await ResetPasswordAsync(id);
    (await second.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task AnUnusedSessionExpiresAndAUsedOneIsExtended()
  {
    var (id, email) = await CreateStaffAsync("Sales");
    using var client = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);

    await SetExpiryAsync(id, DateTime.UtcNow.AddMinutes(5));
    (await client.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    using (var scope = fixture.Factory.Services.CreateScope())
    {
      var session = await scope.ServiceProvider.GetRequiredService<AppDbContext>().StaffSessions
        .SingleAsync(s => s.StaffUserId == id, _ct);
      session.ExpiresAtUtc.ShouldBeGreaterThan(DateTime.UtcNow.AddHours(11));
    }

    await SetExpiryAsync(id, DateTime.UtcNow.AddMinutes(-1));
    (await client.GetAsync("/Auth/Session", _ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task AnEmailBelongsToOnePerson()
  {
    var (_, email) = await CreateStaffAsync("Sales");
    (await ErrorAsync(await CreateAsync(email.ToUpperInvariant(), "Sales"))).ShouldBe("staff.email_taken");
  }

  [Fact]
  public async Task AnAdministratorCannotShutThemselvesOut()
  {
    var me = (await _admin.GetFromJsonAsync<CurrentStaffDto>("/Auth/Session", _ct))!;

    foreach (var (roles, isActive) in new[] { (new[] { "Sales" }, true), (["Administrator"], false) })
    {
      var response = await _admin.PutAsJsonAsync($"/Staff/{me.Id}",
        new { name = "Me", email = me.Email, roles, isActive }, _ct);
      (await ErrorAsync(response)).ShouldBe("staff.own_access");
    }
  }

  [Fact]
  public async Task StaffAreListedWithTheirRoles()
  {
    var (id, email) = await CreateStaffAsync("Sales", "Warehouse");

    var page = await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<StaffMemberDto>>($"/Staff?search={email}", _ct);

    var person = page!.Items.Single();
    person.Id.ShouldBe(id);
    person.Roles.ShouldBe(["Sales", "Warehouse"]);
    (await _admin.PostAsJsonAsync("/Staff", new { name = "X", email = "x@example.com", roles = new[] { "King" },
      temporaryPassword = TemporaryPassword }, _ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  private static string WithDates(string url) => url == "/Sales/Report" ? url + "?from=2026-01-01&to=2026-01-31" : url;

  private async Task<HttpClient> CreateSignedInAsync(string role)
  {
    var (_, email) = await CreateStaffAsync(role);
    using var first = await fixture.Factory.SignInAsync(email, TemporaryPassword, _ct);
    (await ChangePasswordAsync(first, TemporaryPassword, OwnPassword)).EnsureSuccessStatusCode();
    return await fixture.Factory.SignInAsync(email, OwnPassword, _ct);
  }

  private async Task<(int Id, string Email)> CreateStaffAsync(params string[] roles)
  {
    var email = $"{Guid.NewGuid():N}@example.com";
    var response = await CreateAsync(email, roles);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return ((await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id, email);
  }

  private Task<HttpResponseMessage> CreateAsync(string email, params string[] roles) =>
    _admin.PostAsJsonAsync("/Staff", new { name = "موظف", email, roles, temporaryPassword = TemporaryPassword }, _ct);

  private async Task UpdateAsync(int id, string email, string[] roles, bool isActive) =>
    (await _admin.PutAsJsonAsync($"/Staff/{id}", new { name = "موظف", email, roles, isActive }, _ct))
      .StatusCode.ShouldBe(HttpStatusCode.NoContent);

  private async Task ResetPasswordAsync(int id) =>
    (await _admin.PostAsJsonAsync($"/Staff/{id}/ResetPassword", new { temporaryPassword = TemporaryPassword }, _ct))
      .StatusCode.ShouldBe(HttpStatusCode.NoContent);

  private Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string currentPassword, string newPassword) =>
    client.PostAsJsonAsync("/Auth/ChangePassword", new { currentPassword, newPassword }, _ct);

  private async Task<string?> SignInErrorAsync(string email, string password)
  {
    using var client = fixture.Factory.CreateClient();
    return await ErrorAsync(await client.PostAsJsonAsync("/Auth/SignIn", new { email, password }, _ct));
  }

  private async Task<string?> ErrorAsync(HttpResponseMessage response)
  {
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    return (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString();
  }

  private async Task SetExpiryAsync(int staffId, DateTime expiresAtUtc)
  {
    using var scope = fixture.Factory.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().StaffSessions
      .Where(s => s.StaffUserId == staffId)
      .ExecuteUpdateAsync(update => update.SetProperty(s => s.ExpiresAtUtc, expiresAtUtc), _ct);
  }
}
