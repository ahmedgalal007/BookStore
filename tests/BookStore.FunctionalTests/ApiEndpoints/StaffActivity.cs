using System.Net;
using System.Net.Http.Json;
using BookStore.Infrastructure.Activity;
using BookStore.Infrastructure.Data;
using BookStore.UseCases;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Contributors.Create;
using BookStore.UseCases.Contributors.Delete;
using BookStore.UseCases.Contributors.Update;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Shop;
using BookStore.UseCases.Staff;
using BookStore.Web.Extensions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class StaffActivityOnPostgres(PostgresFixture fixture) : StaffActivity(fixture), IClassFixture<PostgresFixture>;

public class StaffActivityOnSqlServer(SqlServerFixture fixture)
  : StaffActivity(fixture), IClassFixture<SqlServerFixture>;

public class StaffActivityOnSqlite(SqliteFixture fixture) : StaffActivity(fixture), IClassFixture<SqliteFixture>;

/// <summary>The log of who did what.</summary>
public abstract class StaffActivity(DatabaseFixture fixture) : IAsyncLifetime
{
  private const string Password = "a-very-secret-password";

  private HttpClient _admin = null!;
  private CurrentStaffDto _me = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync()
  {
    _admin = await fixture.Factory.CreateAdministratorClientAsync(_ct);
    _me = (await _admin.GetFromJsonAsync<CurrentStaffDto>("/Auth/Session", _ct))!;
  }

  public ValueTask DisposeAsync()
  {
    _admin?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task ChangesToABookShowTheOldAndNewValues()
  {
    var title = $"كتاب {Guid.NewGuid():N}";
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var id = await CreateAsync("/Books", new { title, publisherId, price = 100, currency = "EGP", stockQuantity = 5 });
    var changed = new { title, publisherId, price = 120.5m, currency = "EGP", isActive = false };
    await PutAsync($"/Books/{id}", changed);
    await PutAsync($"/Books/{id}", changed); // Changes nothing.
    await PostAsync($"/Books/{id}/StockAdjustments", new { change = -2 });
    (await _admin.PostAsJsonAsync($"/Books/{id}/StockAdjustments", new { change = -100 }, _ct)).StatusCode
      .ShouldBe(HttpStatusCode.BadRequest);

    var entries = await ListAsync($"search={Uri.EscapeDataString(title.ToUpperInvariant())}&subject=Book");

    entries.Select(e => e.Action).ShouldBe(["stock.adjusted", "book.changed", "book.added"]);
    entries.ShouldAllBe(e => e.StaffId == _me.Id && e.StaffName == _me.Name && e.SubjectId == id && e.SubjectText == title);
    entries[0].Details.ShouldBe([new("StockReason", null, "Correction"), new("Stock", "5", "3")]);
    entries[1].Details.ShouldBe([new("Price", "100 EGP", "120.5 EGP"), new("BookIsSold", "true", "false")]);
    entries[2].Details.ShouldBe([new("Price", null, "100 EGP"), new("Stock", null, "5")]);
    entries[0].OccurredAtUtc.ShouldBe(DateTime.UtcNow, TimeSpan.FromMinutes(5));
  }

  [Fact]
  public async Task AnOrdersNumberFindsItsShipmentsAndReturns()
  {
    var (orderId, bookId, _) = await CreateOrderAsync();
    var invoiceId = await ConfirmAsync(orderId);
    await PostAsync($"/Invoices/{invoiceId}/Payments", new { amount = 200, method = "Cash" });
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });
    await PostAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري" });
    await PostAsync($"/Shipments/{shipmentId}/Deliver");
    var returnId = await CreateAsync($"/Orders/{orderId}/Returns",
      new { reason = "Damaged", items = new[] { new { bookId, quantity = 1 } } });
    await PostAsync($"/Returns/{returnId}/Receive", new { items = new[] { new { bookId, restocked = 0, damaged = 1 } } });

    var entries = await ListAsync($"search={DocumentNumber.ForOrder(orderId)}");

    var shipment = new ActivityDetail("Shipment", null, DocumentNumber.ForShipment(shipmentId));
    var customerReturn = new ActivityDetail("Return", null, DocumentNumber.ForReturn(returnId));
    entries.ShouldAllBe(e => e.SubjectId == orderId);
    entries.Reverse().Select(e => (e.Action, string.Join(" ", e.Details.Select(d => d.To)))).ShouldBe([
      ("order.created", "200 EGP"), ("order.confirmed", ""), ("shipment.prepared", "2"),
      ("shipment.shipped", $"{shipment.To} البريد المصري"), ("shipment.delivered", shipment.To!),
      ("return.opened", "1 Damaged"), ("return.received", $"{customerReturn.To} 0 1")]);

    var payment = (await ListAsync($"search={DocumentNumber.ForInvoice(invoiceId)}")).Single();
    (payment.Action, payment.Subject, payment.SubjectId).ShouldBe(("payment.recorded", "Invoice", invoiceId));
    payment.Details.ShouldBe([new("Amount", null, "200 EGP"), new("PaymentMethod", null, "Cash")]);
  }

  [Fact]
  public async Task PublisherTermsAndPayoutsAreFoundUnderThePublisher()
  {
    var (orderId, _, publisherId) = await CreateOrderAsync();
    await ConfirmAsync(orderId);
    await PutAsync($"/Publishers/{publisherId}/PayoutTerms",
      new { sharePercent = 50, shareBasis = "CoverPrice", paymentDays = 30 });
    var today = BusinessCalendar.DayOf(DateTime.UtcNow);
    var payoutId = await CreateAsync($"/Publishers/{publisherId}/Payouts",
      new { amount = 20, method = "Cheque", paidOn = today });
    await PostAsync($"/Payouts/{payoutId}/Cancel");

    var entries = (await ListAsync("subject=Publisher")).Where(e => e.SubjectId == publisherId).ToList();

    entries.Select(e => e.Action)
      .ShouldBe(["payout.cancelled", "payout.recorded", "payout_terms.changed", "publisher.added"]);
    entries[0].Details.ShouldBe([new("Amount", null, "20 EGP"), new("PaymentMethod", null, "Cheque")]);
    entries[1].Details.ShouldBe([.. entries[0].Details, new("PaidOn", null, today.ToString("O"))]);
    entries[2].Details.ShouldBe([new("SharePercent", "60", "50"), new("ShareBasis", "SalePrice", "CoverPrice")]);
  }

  [Fact]
  public async Task ACustomersContactDetailsStayOutOfTheLog()
  {
    var id = await CreateAsync("/Customers", new { name = "مكتبة", type = "Library", discountPercent = 5 });
    await PutAsync($"/Customers/{id}",
      new { name = "مكتبة", type = "Library", discountPercent = 10, phone = "01000000000", address = "شارع النيل" });
    await PutAsync($"/Customers/{id}/TaxDetails", new { type = "Person", taxId = "29001011234567" });

    var entries = (await ListAsync("subject=Customer")).Where(e => e.SubjectId == id).ToList();

    entries.Select(e => e.Action).ShouldBe(["customer.tax_details_changed", "customer.changed", "customer.added"]);
    entries[0].Details.ShouldBeEmpty();
    entries[1].Details.ShouldBe([new("DiscountPercent", "5", "10"), new("Phone", null, null), new("Address", null, null)]);
  }

  [Fact]
  public async Task SettingsShowOnlyWhatChanged()
  {
    var profile = new Dictionary<string, object> { ["standardRate"] = 14, ["companyName"] = "شركة", ["city"] = "القاهرة" };
    await PutAsync("/Tax/Profile", profile);
    await PutAsync("/Tax/Profile", profile);
    profile["standardRate"] = 15;
    profile["city"] = "الجيزة";
    await PutAsync("/Tax/Profile", profile);
    await PutAsync("/ExchangeRates/KWD", new { rateToBase = 150.25m });
    await PutAsync("/ExchangeRates/KWD", new { rateToBase = 151 });

    var settings = await ListAsync("subject=TaxSettings");
    settings.Count.ShouldBe(2);
    settings[0].Details.ShouldBe([new("Address", null, null), new("StandardRate", "14", "15")]);

    var rates = await ListAsync("subject=ExchangeRate&search=kwd");
    rates.Select(e => e.Details.Single()).ShouldBe([new("RateToEgp", "150.25", "151"), new("RateToEgp", null, "150.25")]);
  }

  [Fact]
  public async Task StaffAccountsAreLoggedWithoutPasswords()
  {
    var (id, email) = await CreateStaffAsync("Sales");
    using (var person = await fixture.Factory.SignInAsync(email, Password + "1", _ct))
    {
      var wrong = await person.PostAsJsonAsync("/Auth/ChangePassword",
        new { currentPassword = "wrong", newPassword = Password + "2" }, _ct);
      wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await person.PostAsJsonAsync("/Auth/ChangePassword",
        new { currentPassword = Password + "1", newPassword = Password + "2" }, _ct)).EnsureSuccessStatusCode();
    }

    var roles = new[] { "Sales", "Warehouse" };
    await PutAsync($"/Staff/{id}", new { name = "موظف", email, roles, isActive = false });
    await PutAsync($"/Staff/{id}", new { name = "موظف", email, roles, isActive = false }); // Changes nothing.
    await PostAsync($"/Staff/{id}/ResetPassword", new { temporaryPassword = Password + "3" });

    // Neither a taken email nor a weak password leaves a trace.
    foreach (var (otherEmail, password) in new[] { (email, Password), ($"{Guid.NewGuid():N}@example.com", "short") })
    {
      (await _admin.PostAsJsonAsync("/Staff", new { name = "X", email = otherEmail, roles, temporaryPassword = password },
        _ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    var entries = (await ListAsync("subject=Staff")).Where(e => e.SubjectId == id).ToList();
    entries.Select(e => (e.Action, e.StaffId)).ShouldBe([("staff.password_reset", _me.Id), ("staff.changed", _me.Id),
      ("staff.password_changed", id), ("staff.added", _me.Id)]);
    entries[0].Details.ShouldBeEmpty();
    entries[1].Details.ShouldBe([new("AccountIsOn", "true", "false"), new("Roles", "Sales", "Sales, Warehouse")]);
    entries[2].Details.ShouldBeEmpty();
    entries[3].Details.ShouldBe([new("Roles", null, "Sales"), new("Email", null, email)]);

    (await ListAsync($"staff_id={id}")).Single().Action.ShouldBe("staff.password_changed");
    using var scope = fixture.Factory.Services.CreateScope();
    (await scope.ServiceProvider.GetRequiredService<AppDbContext>().ActivityEntries.ToListAsync(_ct))
      .ShouldAllBe(e => !e.Details.Any(d => $"{d.From}{d.To}".Contains(Password)) && e.SubjectText != "X");
  }

  [Fact]
  public async Task OnlyManagersAndAdministratorsCanReadIt()
  {
    foreach (var (role, status) in new[] { ("Manager", HttpStatusCode.OK), ("Accountant", HttpStatusCode.Forbidden) })
    {
      var (_, email) = await CreateStaffAsync(role);
      using (var first = await fixture.Factory.SignInAsync(email, Password + "1", _ct))
      {
        (await first.PostAsJsonAsync("/Auth/ChangePassword",
          new { currentPassword = Password + "1", newPassword = Password }, _ct)).EnsureSuccessStatusCode();
      }

      using var client = await fixture.Factory.SignInAsync(email, Password, _ct);
      (await client.GetAsync("/Activity", _ct)).StatusCode.ShouldBe(status);
      (await client.GetAsync("/Activity/People", _ct)).StatusCode.ShouldBe(status);
    }
  }

  [Fact]
  public async Task ItCanBeFilteredByDay()
  {
    await CreateAsync("/Publishers", new { name = "ناشر" });
    var today = BusinessCalendar.DayOf(DateTime.UtcNow);

    (await ListAsync($"from={today.AddDays(-1):O}&to={today.AddDays(1):O}")).ShouldNotBeEmpty();
    (await ListAsync($"from={today.AddDays(2):O}")).ShouldBeEmpty();
    (await ListAsync($"to={today.AddDays(-2):O}")).ShouldBeEmpty();
    (await _admin.GetAsync("/Activity?subject=Weather", _ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await _admin.GetFromJsonAsync<List<ActivityPersonDto>>("/Activity/People", _ct))!
      .ShouldContain(new ActivityPersonDto(_me.Id, _me.Name));
  }

  private async Task<IReadOnlyList<ActivityDto>> ListAsync(string filter) =>
    (await _admin.GetFromJsonAsync<BookStore.UseCases.PagedResult<ActivityDto>>($"/Activity?per_page=100&{filter}", _ct))!.Items;

  private async Task<(int OrderId, int BookId, int PublisherId)> CreateOrderAsync()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "ناشر" });
    var bookId = await CreateAsync("/Books",
      new { title = "كتاب", publisherId, price = 100, currency = "EGP", stockQuantity = 10 });
    var customerId = await CreateAsync("/Customers", new { name = "مكتبة", type = "Library", address = "القاهرة" });
    var orderId = await CreateAsync("/Orders",
      new { customerId, currency = "EGP", items = new[] { new { bookId, quantity = 2 } } });
    return (orderId, bookId, publisherId);
  }

  private async Task<int> ConfirmAsync(int orderId)
  {
    var response = await _admin.PostAsync($"/Orders/{orderId}/Confirm", null, _ct);
    response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(_ct));
    using var scope = fixture.Factory.Services.CreateScope();
    return (await scope.ServiceProvider.GetRequiredService<AppDbContext>().Invoices.AsNoTracking().ToListAsync(_ct))
      .Single(invoice => invoice.OrderId.Value == orderId).Id.Value;
  }

  private async Task<(int Id, string Email)> CreateStaffAsync(string role)
  {
    var email = $"{Guid.NewGuid():N}@example.com";
    return (await CreateAsync("/Staff",
      new { name = "موظف", email, roles = new[] { role }, temporaryPassword = Password + "1" }), email);
  }

  private async Task<int> CreateAsync(string url, object body)
  {
    var response = await _admin.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task PostAsync(string url, object? body = null)
  {
    var response = await _admin.PostAsJsonAsync(url, body ?? new { }, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

  private async Task PutAsync(string url, object body)
  {
    var response = await _admin.PutAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }
}

public class StaffActionList
{
  // Signing in and out, asking the tax authority for news, and the template's sample.
  private static readonly Type[] _notLogged = [typeof(SignInCommand), typeof(SignOutCommand),
    typeof(RefreshElectronicInvoiceCommand), typeof(RefreshElectronicCreditNoteCommand), typeof(RefreshReceiptCommand),
    typeof(CreateContributorCommand), typeof(UpdateContributorCommand), typeof(DeleteContributorCommand)];

  [Fact]
  public void EveryCommandForStaffIsLogged()
  {
    // Customers' own commands are under Shop.
    var commands = typeof(ICurrentStaff).Assembly.GetTypes()
      .Where(type => typeof(IBaseCommand).IsAssignableFrom(type) && !type.Namespace!.StartsWith(typeof(ShopSettings).Namespace!));

    commands.Except(_notLogged).Except(StaffAction.All.Keys).ShouldBeEmpty(
      "Add these commands to StaffAction, or here if they are not worth logging.");
  }

  [Fact]
  public void EveryActionHasATextInBothLanguages()
  {
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (!File.Exists(Path.Combine(directory!.FullName, "BookStore.slnx"))) directory = directory.Parent;
    var resources = Path.Combine(directory.FullName, "src", "BookStore.Admin", "Resources");
    var keys = StaffAction.All.Values.Select(action => $"Activity_{action.Name}")
      .Concat(ActivitySubjects.All.Select(subject => $"ActivitySubject_{subject}"));

    foreach (var file in new[] { "SharedResource.resx", "SharedResource.ar.resx" })
    {
      var texts = File.ReadAllText(Path.Combine(resources, file));
      keys.Where(key => !texts.Contains($"name=\"{key}\"")).ShouldBeEmpty(file);
    }
  }
}
