using System.Net.Http.Json;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Shop;
using BookStore.Web.Extensions;
using BookStore.Web.Shop.Accounts;
using Microsoft.EntityFrameworkCore;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class OrderEmailFlowOnPostgres(PostgresFixture fixture)
  : OrderEmailFlow(fixture), IClassFixture<PostgresFixture>;

public class OrderEmailFlowOnSqlServer(SqlServerFixture fixture)
  : OrderEmailFlow(fixture), IClassFixture<SqlServerFixture>;

public class OrderEmailFlowOnSqlite(SqliteFixture fixture) : OrderEmailFlow(fixture), IClassFixture<SqliteFixture>;

/// <summary>The emails that customers get while staff work on their orders.</summary>
public abstract class OrderEmailFlow(DatabaseFixture fixture) : IAsyncLifetime
{
  private HttpClient _admin = null!;
  private readonly string _email = $"{Guid.NewGuid():N}@example.com";
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  public async ValueTask InitializeAsync() => _admin = await fixture.Factory.CreateAdministratorClientAsync(_ct);

  public ValueTask DisposeAsync()
  {
    _admin?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task ACustomerOfTheStorefrontHearsOfTheConfirmationAndOfEachParcelOnce()
  {
    var bookId = await CreateBookAsync();
    var orderId = await PlaceOnStorefrontAsync(bookId, 3);
    await SendDueAsync();
    ReceivedEmails().ShouldBeEmpty();

    await CreateAsync($"/Orders/{orderId}/Confirm");
    await SendDueAsync();
    await SendDueAsync();

    var confirmed = ReceivedEmails().ShouldHaveSingleItem();
    confirmed.ShouldContain($"ORD-{orderId:D6}");
    confirmed.ShouldContain("INV-");
    confirmed.ShouldContain("كتاب × 3: 300.00 EGP");
    confirmed.ShouldContain("350.00 EGP");
    confirmed.ShouldContain($"{CustomWebApplicationFactory.StorefrontUrl}/orders/{orderId}");

    await ShipAsync(orderId, bookId, 1, "EG1");
    await SendDueAsync();
    ReceivedEmails().Count.ShouldBe(2);
    ReceivedEmails()[1].ShouldContain("EG1");
    ReceivedEmails()[1].ShouldContain("كتاب × 1");
    ReceivedEmails()[1].ShouldContain("The rest will follow");

    await ShipAsync(orderId, bookId, 2, "EG2");
    await SendDueAsync();
    ReceivedEmails().Count.ShouldBe(3);
    ReceivedEmails()[2].ShouldContain("EG2");
    ReceivedEmails()[2].ShouldNotContain("The rest will follow");
  }

  [Fact]
  public async Task ACustomerWithoutAnAccountGetsNoLinkToTheStorefront()
  {
    var orderId = await CreateForStaffCustomerAsync(_email);
    await CreateAsync($"/Orders/{orderId}/Confirm");
    await SendDueAsync();

    ReceivedEmails().ShouldHaveSingleItem().ShouldNotContain(CustomWebApplicationFactory.StorefrontUrl);
  }

  [Fact]
  public async Task NothingIsSentWithoutAnAddressOrAfterACancellation()
  {
    var withoutAddress = await CreateForStaffCustomerAsync(null);
    await CreateAsync($"/Orders/{withoutAddress}/Confirm");
    var cancelled = await CreateForStaffCustomerAsync(_email);
    await CreateAsync($"/Orders/{cancelled}/Confirm");
    (await _admin.PostAsync($"/Orders/{cancelled}/Cancel", null, _ct)).EnsureSuccessStatusCode();
    await SendDueAsync();

    ReceivedEmails().ShouldBeEmpty();
    foreach (var orderId in new[] { withoutAddress, cancelled })
    {
      var email = await EmailOfAsync(orderId);
      email.SentAtUtc.ShouldBeNull();
      email.NextAttemptAtUtc.ShouldBeNull();
    }
  }

  [Fact]
  public async Task AnOrderIsConfirmedWhileTheMailServerIsDownAndTheEmailIsTriedAgain()
  {
    fixture.Factory.RefusedAddresses[_email] = true;
    var orderId = await CreateForStaffCustomerAsync(_email);
    await CreateAsync($"/Orders/{orderId}/Confirm");
    await SendDueAsync();

    var waiting = await EmailOfAsync(orderId);
    waiting.Attempts.ShouldBe(1);
    waiting.NextAttemptAtUtc!.Value.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(4));

    fixture.Factory.RefusedAddresses.TryRemove(_email, out _);
    await SendDueAsync();
    ReceivedEmails().ShouldBeEmpty();
    await MakeDueAsync(orderId);
    await SendDueAsync();
    ReceivedEmails().ShouldHaveSingleItem();
    (await EmailOfAsync(orderId)).SentAtUtc.ShouldNotBeNull();
  }

  [Fact]
  public async Task AnEmailIsGivenUpAfterTheLastAttempt()
  {
    fixture.Factory.RefusedAddresses[_email] = true;
    var orderId = await CreateForStaffCustomerAsync(_email);
    await CreateAsync($"/Orders/{orderId}/Confirm");
    for (var i = 0; i < OrderEmail.RetryDelays.Count; i++)
    {
      await SendDueAsync();
      await MakeDueAsync(orderId);
    }

    await SendDueAsync();

    var email = await EmailOfAsync(orderId);
    email.NextAttemptAtUtc.ShouldBeNull();
    email.SentAtUtc.ShouldBeNull();
  }

  [Fact]
  public async Task SeveralServersSendAnEmailOnce()
  {
    var orderId = await CreateForStaffCustomerAsync(_email);
    await CreateAsync($"/Orders/{orderId}/Confirm");

    await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(SendDueAsync, _ct)));

    ReceivedEmails().ShouldHaveSingleItem();
  }

  private List<string> ReceivedEmails() =>
    fixture.Factory.Emails.Where(e => e.To == _email).Select(e => e.Body).ToList();

  private Task SendDueAsync() => fixture.Factory.Services.GetRequiredService<OrderEmailSender>().SendDueAsync(_ct);

  private async Task<OrderEmail> EmailOfAsync(int orderId)
  {
    using var scope = fixture.Factory.Services.CreateScope();
    return await scope.ServiceProvider.GetRequiredService<AppDbContext>().OrderEmails
      .SingleAsync(e => e.OrderId == BookStore.Core.OrderAggregate.OrderId.From(orderId), _ct);
  }

  private async Task MakeDueAsync(int orderId)
  {
    using var scope = fixture.Factory.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().OrderEmails
      .Where(e => e.OrderId == BookStore.Core.OrderAggregate.OrderId.From(orderId))
      .ExecuteUpdateAsync(set => set.SetProperty(e => e.NextAttemptAtUtc, DateTime.UtcNow.AddMinutes(-1)), _ct);
  }

  private async Task<int> PlaceOnStorefrontAsync(int bookId, int quantity)
  {
    using var customer = fixture.Factory.CreateClient();
    var registered = await customer.PostAsJsonAsync("/Shop/Auth/Register",
      new { name = "قارئة", type = "Individual", email = _email, password = "my-password" }, _ct);
    customer.DefaultRequestHeaders.Authorization =
      new("Bearer", (await registered.Content.ReadFromJsonAsync<CustomerSignInResponse>(_ct))!.Token);
    var response = await customer.PostAsJsonAsync("/Shop/Orders", new
    {
      checkoutId = Guid.NewGuid(),
      currency = "EGP",
      phone = "01000000009",
      shippingAddress = "القاهرة",
      expectedTotal = 100 * quantity + 50,
      items = new[] { new { bookId, quantity } }
    }, _ct);
    response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task<int> CreateForStaffCustomerAsync(string? email)
  {
    var bookId = await CreateBookAsync();
    var customerId = await CreateAsync("/Customers",
      new { name = "مكتبة", type = "Bookstore", email, address = "الجيزة", discountPercent = 0 });
    return await CreateAsync("/Orders",
      new { customerId, currency = "EGP", shippingFee = 0, items = new[] { new { bookId, quantity = 1 } } });
  }

  private async Task ShipAsync(int orderId, int bookId, int quantity, string trackingNumber)
  {
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments",
      new { items = new[] { new { bookId, quantity } } });
    (await _admin.PostAsJsonAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري", trackingNumber },
      _ct)).EnsureSuccessStatusCode();
  }

  private async Task<int> CreateBookAsync()
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    return await CreateAsync("/Books", new { title = "كتاب", publisherId, price = 100, stockQuantity = 5 });
  }

  private async Task<int> CreateAsync(string url, object? body = null)
  {
    var response = body is null ? await _admin.PostAsync(url, null, _ct) : await _admin.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }
}
