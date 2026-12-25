using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookStore.Infrastructure.Eta;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Tax;
using BookStore.Web.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BookStore.FunctionalTests.ApiEndpoints;

public class TaxOnPostgres(PostgresFixture fixture) : TaxAndElectronicInvoices(fixture), IClassFixture<PostgresFixture>;

public class TaxOnSqlServer(SqlServerFixture fixture) : TaxAndElectronicInvoices(fixture), IClassFixture<SqlServerFixture>;

public class TaxOnSqlite(SqliteFixture fixture) : TaxAndElectronicInvoices(fixture), IClassFixture<SqliteFixture>;

/// <summary>VAT on orders and invoices, and the way of invoices and receipts to the tax authority and back.</summary>
public abstract class TaxAndElectronicInvoices(DatabaseFixture fixture) : IAsyncLifetime
{
  private HttpClient _client = null!;
  private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

  private FakeTaxAuthority TaxAuthority => fixture.Factory.TaxAuthority;

  public async ValueTask InitializeAsync()
  {
    _client = await fixture.Factory.CreateAdministratorClientAsync(_ct);
    await PutAsync("/Tax/Profile", Profile());
  }

  public ValueTask DisposeAsync()
  {
    _client?.Dispose();
    return ValueTask.CompletedTask;
  }

  [Fact]
  public async Task TheTaxDetailsAreKept()
  {
    var profile = await GetAsync<TaxProfileDto>("/Tax/Profile");
    profile.ChargesVat.ShouldBeTrue();
    profile.CompanyName.ShouldBe("شركة التوزيع");
    profile.Governorate.ShouldBe("القاهرة");
    profile.ElectronicInvoicing.ShouldBe("Test");

    (await ErrorOfAsync(await _client.PutAsJsonAsync("/Tax/Profile", Profile(registrationNumber: "12"), _ct)))
      .ShouldBe("tax.wrong_registration_number");
  }

  [Fact]
  public async Task BooksAreExemptAndOtherGoodsAreTaxed()
  {
    var before = await GetVatReportAsync();
    var orderId = await CreateOrderAsync(await CreateBusinessAsync(), shippingFee: 20);

    var order = await GetAsync<OrderDto>($"/Orders/{orderId}");
    order.Subtotal.ShouldBe(250);
    order.Vat.ShouldBe(7);
    order.Total.ShouldBe(277);
    (await GetAsync<BookStore.UseCases.PagedResult<OrderSummaryDto>>("/Orders")).Items
      .Single(o => o.Id == orderId).Total.ShouldBe(277);

    var invoice = await GetAsync<InvoiceDto>($"/Invoices/{await ConfirmAsync(orderId)}");
    invoice.Total.ShouldBe(277);
    invoice.Vat.ShouldBe(7);
    invoice.Lines.Select(l => (l.VatTreatment, l.VatRate, l.Vat))
      .ShouldBe([("Exempt", 0, 0), ("Standard", 14, 7)], ignoreOrder: true);

    var after = await GetVatReportAsync();
    (after.Vat - before.Vat).ShouldBe(7);
    (after.Sales - before.Sales).ShouldBe(270);
    (SalesOf(after, "Exempt") - SalesOf(before, "Exempt")).ShouldBe(220);
  }

  [Fact]
  public async Task AReturnGivesTheVatBack()
  {
    var before = await GetVatReportAsync();
    var orderId = await CreateOrderAsync(await CreateBusinessAsync(), shippingFee: 20);
    var invoiceId = await ConfirmAsync(orderId);
    await ReturnOneOfEachAsync(orderId);

    var customerReturn = (await GetAsync<OrderDto>($"/Orders/{orderId}")).Returns.Single();
    customerReturn.Credit.ShouldBe(157);
    customerReturn.CreditVat.ShouldBe(7);
    var invoice = await GetInvoiceAsync(invoiceId);
    invoice.CreditedAmount.ShouldBe(157);
    invoice.Balance.ShouldBe(120);

    // What is left is one book and the shipping.
    var after = await GetVatReportAsync();
    (after.Vat - before.Vat).ShouldBe(0);
    (after.Sales - before.Sales).ShouldBe(120);
    (SalesOf(after, "Standard") - SalesOf(before, "Standard")).ShouldBe(0);
  }

  [Fact]
  public async Task AnInvoiceIsSignedSentCheckedAndCancelled()
  {
    var orderId = await CreateOrderAsync(await CreateBusinessAsync(), shippingFee: 20);
    var invoiceId = await ConfirmAsync(orderId);
    var url = $"/Invoices/{invoiceId}/ElectronicInvoice";

    await PostAsync(url);
    var sent = (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!;
    sent.Status.ShouldBe("Submitted");
    sent.IsProduction.ShouldBeFalse();
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.already_sent");

    var document = TaxAuthority.DocumentOf(NumberOf(invoiceId));
    document.GetProperty("documentType").GetString().ShouldBe("i");
    document.GetProperty("receiver").GetProperty("id").GetString().ShouldBe("987654321");
    document.GetProperty("invoiceLines").GetArrayLength().ShouldBe(3);
    document.GetProperty("netAmount").GetDecimal().ShouldBe(270);
    document.GetProperty("totalAmount").GetDecimal().ShouldBe(277);

    await PostAsync($"{url}/Refresh");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("Valid");
    (await GetAsync<BookStore.UseCases.PagedResult<InvoiceSummaryDto>>("/Invoices")).Items
      .Single(i => i.Id == invoiceId).ElectronicStatus.ShouldBe("Valid");

    (await ErrorOfAsync(await _client.PostAsync($"/Orders/{orderId}/Cancel", null, _ct)))
      .ShouldBe("order.has_electronic_invoice");
    await PostAsync($"{url}/Cancel", new { reason = "بيانات خاطئة" });
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("CancellationRequested");
    await PostAsync($"{url}/Refresh");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("Cancelled");
    await PostAsync($"/Orders/{orderId}/Cancel");
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("invoice.void");

    // Neither checking the status nor the attempts that were turned down are in the activity log.
    var activity = await GetAsync<BookStore.UseCases.PagedResult<ActivityDto>>($"/Activity?search={NumberOf(invoiceId)}");
    activity.Items.Select(e => (e.Action, e.Details.SingleOrDefault()?.To))
      .ShouldBe([("einvoice.cancelled", "بيانات خاطئة"), ("einvoice.sent", null)]);
  }

  [Fact]
  public async Task ARefusedInvoiceSaysWhyAndCanBeSentAgain()
  {
    var invoiceId = await ConfirmAsync(await CreateOrderAsync(await CreateBusinessAsync()));
    var url = $"/Invoices/{invoiceId}/ElectronicInvoice";

    TaxAuthority.Behaviours[NumberOf(invoiceId)] = FakeTaxAuthority.Behaviour.Refuse;
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.refused");
    var refused = (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!;
    refused.Status.ShouldBe("Failed");
    refused.Error!.ShouldContain("Unknown item code (itemCode)");

    TaxAuthority.Behaviours[NumberOf(invoiceId)] = FakeTaxAuthority.Behaviour.FindMistakes;
    await PostAsync(url);
    await PostAsync($"{url}/Refresh");
    var invalid = (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!;
    invalid.Status.ShouldBe("Invalid");
    invalid.Error.ShouldBe("Taxpayer: The buyer isn't registered");
  }

  [Fact]
  public async Task ALostAnswerNeverSendsAnInvoiceTwice()
  {
    var invoiceId = await ConfirmAsync(await CreateOrderAsync(await CreateBusinessAsync()));
    var url = $"/Invoices/{invoiceId}/ElectronicInvoice";

    TaxAuthority.Behaviours[NumberOf(invoiceId)] = FakeTaxAuthority.Behaviour.LoseAnswer;
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.no_answer");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("Sending");
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.already_sent");

    await PostAsync($"{url}/Refresh");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("Submitted");
    TaxAuthority.CountOf(NumberOf(invoiceId)).ShouldBe(1);
  }

  [Fact]
  public async Task ALateCancellationIsRefused()
  {
    var invoiceId = await ConfirmAsync(await CreateOrderAsync(await CreateBusinessAsync()));
    var url = $"/Invoices/{invoiceId}/ElectronicInvoice";
    await PostAsync(url);
    await PostAsync($"{url}/Refresh");

    TaxAuthority.Behaviours[NumberOf(invoiceId)] = FakeTaxAuthority.Behaviour.RefuseCancellation;
    (await ErrorOfAsync(await _client.PostAsJsonAsync($"{url}/Cancel", new { reason = "x" }, _ct)))
      .ShouldBe("einvoice.cancel_too_late");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice!.Status.ShouldBe("Valid");
  }

  [Fact]
  public async Task TheBuyersDetailsAreNeeded()
  {
    var bookstoreId = await CreateCustomerAsync("Bookstore");
    var invoiceId = await ConfirmAsync(await CreateOrderAsync(bookstoreId));
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{invoiceId}/ElectronicInvoice", null, _ct)))
      .ShouldBe("einvoice.customer_incomplete");
    (await GetInvoiceAsync(invoiceId)).ElectronicInvoice.ShouldBeNull();

    // A person can stay anonymous on a small invoice only.
    var personId = await CreateCustomerAsync("Individual");
    await PostAsync($"/Invoices/{await ConfirmAsync(await CreateOrderAsync(personId))}/ElectronicInvoice");
    var largeId = await ConfirmAsync(await CreateOrderAsync(personId, copies: 500));
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{largeId}/ElectronicInvoice", null, _ct)))
      .ShouldBe("einvoice.national_id_needed");
  }

  [Fact]
  public async Task AForeignBuyerIsAnExportWithoutVat()
  {
    var customerId = await CreateCustomerAsync("Bookstore");
    await PutAsync($"/Customers/{customerId}/TaxDetails", Address("Foreigner", "SA123", "SA"));
    (await GetAsync<CustomerDto>($"/Customers/{customerId}")).TaxDetails!.Country.ShouldBe("SA");
    (await _client.PutAsJsonAsync("/ExchangeRates/USD", new { rateToBase = 50 }, _ct)).EnsureSuccessStatusCode();

    var invoiceId = await ConfirmAsync(await CreateOrderAsync(customerId, currency: "USD"));
    var invoice = await GetInvoiceAsync(invoiceId);
    invoice.Vat.ShouldBe(0);
    invoice.Lines.ShouldAllBe(l => l.VatTreatment == "Export");

    await PostAsync($"/Invoices/{invoiceId}/ElectronicInvoice");
    var document = TaxAuthority.DocumentOf(NumberOf(invoiceId));
    document.GetProperty("documentType").GetString().ShouldBe("ei");
    document.GetProperty("serviceDeliveryDate").GetString()!.ShouldMatch(@"^\d{4}-\d\d-\d\d$");
    document.GetProperty("totalAmount").GetDecimal().ShouldBe(250);
    var value = document.GetProperty("invoiceLines")[0].GetProperty("unitValue");
    value.GetProperty("currencySold").GetString().ShouldBe("USD");
    value.GetProperty("currencyExchangeRate").GetDecimal().ShouldBe(50);
  }

  [Fact]
  public async Task AReturnSendsACreditNoteForTheAcceptedInvoice()
  {
    var customerId = await CreateBusinessAsync();
    var orderId = await CreateOrderAsync(customerId, shippingFee: 20);
    var invoiceUrl = $"/Invoices/{await ConfirmAsync(orderId)}/ElectronicInvoice";
    var returnId = await ReturnOneOfEachAsync(orderId);
    var url = $"/Returns/{returnId}/ElectronicCreditNote";
    var number = $"RET-{returnId:D6}";

    (await GetReturnAsync(orderId)).NeedsCreditNote.ShouldBeFalse();
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.invoice_not_valid");
    await PostAsync(invoiceUrl);
    await PostAsync($"{invoiceUrl}/Refresh");
    (await GetReturnAsync(orderId)).NeedsCreditNote.ShouldBeTrue();

    // The note must agree with the invoice, so newer details of the customer don't matter.
    await PutAsync($"/Customers/{customerId}/TaxDetails", Address("Business", "111111111", "EG"));
    TaxAuthority.Behaviours[number] = FakeTaxAuthority.Behaviour.LoseAnswer;
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.no_answer");
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.already_sent");
    TaxAuthority.Behaviours.TryRemove(number, out _);
    await PostAsync($"{url}/Refresh");
    await PostAsync($"{url}/Refresh");
    var sent = await GetReturnAsync(orderId);
    sent.CreditNote!.Status.ShouldBe("Valid");
    sent.NeedsCreditNote.ShouldBeFalse();
    TaxAuthority.CountOf(number).ShouldBe(1);

    var invoice = TaxAuthority.DocumentOf(NumberOf(sent.InvoiceId));
    var note = TaxAuthority.DocumentOf(number);
    note.GetProperty("documentType").GetString().ShouldBe("c");
    note.GetProperty("references").EnumerateArray().Single().GetString()
      .ShouldBe((await GetInvoiceAsync(sent.InvoiceId)).ElectronicInvoice!.Uuid);
    note.GetProperty("receiver").GetRawText().ShouldBe(invoice.GetProperty("receiver").GetRawText());
    note.GetProperty("invoiceLines").GetArrayLength().ShouldBe(2);
    note.GetProperty("totalAmount").GetDecimal().ShouldBe(157);
    note.GetProperty("taxTotals")[0].GetProperty("amount").GetDecimal().ShouldBe(7);

    (await ErrorOfAsync(await _client.PostAsJsonAsync($"{invoiceUrl}/Cancel", new { reason = "x" }, _ct)))
      .ShouldBe("einvoice.has_credit_note");
    await PostAsync($"{url}/Cancel", new { reason = "خطأ" });
    await PostAsync($"{url}/Refresh");
    (await GetReturnAsync(orderId)).CreditNote!.Status.ShouldBe("Cancelled");
    (await GetAsync<BookStore.UseCases.PagedResult<ReturnDto>>("/Returns")).Items
      .Single(r => r.Id == returnId).NeedsCreditNote.ShouldBeTrue();
    await PostAsync($"{invoiceUrl}/Cancel", new { reason = "x" });
  }

  [Fact]
  public async Task ADeliveredSaleToAPersonGetsAReceiptByItself()
  {
    var personId = await CreateCustomerAsync("Individual");
    var olderId = await CreateOrderAsync(personId);
    await ConfirmAsync(olderId);
    await DeliverAsync(olderId);
    await PutAsync("/Tax/Profile", Profile(issuesReceipts: true));
    (await GetAsync<TaxProfileDto>("/Tax/Profile")).ElectronicReceipts.ShouldBe("Test");

    var orderId = await CreateOrderAsync(personId, shippingFee: 20);
    var invoiceId = await ConfirmAsync(orderId);
    var url = $"/Invoices/{invoiceId}/ElectronicReceipt";
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{invoiceId}/ElectronicInvoice", null, _ct)))
      .ShouldBe("einvoice.needs_receipt");
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("receipt.not_delivered");
    await SendDueReceiptsAsync();
    TaxAuthority.ReceiptsOf(NumberOf(invoiceId)).ShouldBeEmpty();

    await DeliverAsync(orderId);
    (await GetInvoicesAsync("?only_receipt_problems=true")).Items.Single(i => i.Id == invoiceId)
      .ElectronicStatus.ShouldBe("Missing");
    TaxAuthority.TakesReceipts = false;
    await SendDueReceiptsAsync();
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("receipt.sign_in_failed");
    (await GetInvoiceAsync(invoiceId)).ElectronicReceipt.ShouldBeNull();

    TaxAuthority.TakesReceipts = true;
    await SendDueReceiptsAsync();
    await SendDueReceiptsAsync();
    var receipt = (await GetInvoiceAsync(invoiceId)).ElectronicReceipt!;
    receipt.Status.ShouldBe("Valid");
    receipt.PublicUrl.ShouldNotBeNull()
      .ShouldStartWith($"https://preprod.invoicing.eta.gov.eg/receipts/search/{receipt.Uuid}/share/");
    receipt.PublicUrl.ShouldEndWith("Z#Total:277,IssuerRIN:123456789");
    (await GetInvoicesAsync("?only_receipt_problems=true")).Items.ShouldNotContain(i => i.Id == invoiceId);
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.already_sent");

    var sent = TaxAuthority.ReceiptsOf(NumberOf(invoiceId)).ShouldHaveSingleItem();
    sent.GetProperty("documentType").GetProperty("receiptType").GetString().ShouldBe("s");
    sent.GetProperty("buyer").GetProperty("type").GetString().ShouldBe("P");
    sent.GetProperty("seller").GetProperty("deviceSerialNumber").GetString().ShouldBe(FakeTaxAuthority.PointOfSale);
    sent.GetProperty("itemData").GetArrayLength().ShouldBe(3);
    sent.GetProperty("netAmount").GetDecimal().ShouldBe(270);
    sent.GetProperty("totalAmount").GetDecimal().ShouldBe(277);
    sent.GetProperty("paymentMethod").GetString().ShouldBe("C");

    // Sales from before the company issued receipts are left alone.
    var olderInvoice = (await GetAsync<OrderDto>($"/Orders/{olderId}")).InvoiceId!.Value;
    TaxAuthority.ReceiptsOf(NumberOf(olderInvoice)).ShouldBeEmpty();
  }

  [Fact]
  public async Task AReturnGetsAReceiptThatNamesTheSale()
  {
    await PutAsync("/Tax/Profile", Profile(issuesReceipts: true));
    var orderId = await CreateOrderAsync(await CreateCustomerAsync("Individual"), shippingFee: 20);
    var invoiceId = await ConfirmAsync(orderId);
    var returnId = await ReturnOneOfEachAsync(orderId);
    var number = $"RET-{returnId:D6}";
    (await ErrorOfAsync(await _client.PostAsync($"/Returns/{returnId}/ElectronicReceipt", null, _ct)))
      .ShouldBe("receipt.sale_not_valid");

    await PostAsync($"/Invoices/{invoiceId}/ElectronicReceipt");
    await PostAsync($"/Invoices/{invoiceId}/ElectronicReceipt/Refresh");
    var before = await GetReturnAsync(orderId);
    before.NeedsReceipt.ShouldBeTrue();
    before.NeedsCreditNote.ShouldBeFalse();

    // The answer gets lost, so it asks before it would send again.
    TaxAuthority.Behaviours[number] = FakeTaxAuthority.Behaviour.LoseAnswer;
    await SendDueReceiptsAsync();
    TaxAuthority.Behaviours.TryRemove(number, out _);
    (await GetReturnAsync(orderId)).Receipt!.Status.ShouldBe("Sending");
    await SendDueReceiptsAsync();
    await SendDueReceiptsAsync();
    var after = await GetReturnAsync(orderId);
    after.Receipt!.Status.ShouldBe("Valid");
    after.NeedsReceipt.ShouldBeFalse();

    var receipt = TaxAuthority.ReceiptsOf(number).ShouldHaveSingleItem();
    receipt.GetProperty("documentType").GetProperty("receiptType").GetString().ShouldBe("r");
    receipt.GetProperty("header").GetProperty("referenceUUID").GetString()
      .ShouldBe((await GetInvoiceAsync(invoiceId)).ElectronicReceipt!.Uuid);
    receipt.GetProperty("itemData").GetArrayLength().ShouldBe(2);
    receipt.GetProperty("totalAmount").GetDecimal().ShouldBe(157);
    receipt.GetProperty("taxTotals")[0].GetProperty("amount").GetDecimal().ShouldBe(7);
  }

  [Fact]
  public async Task ACorrectedReceiptKeepsItsPlaceInTheChain()
  {
    await PutAsync("/Tax/Profile", Profile(issuesReceipts: true));
    var personId = await CreateCustomerAsync("Individual");
    var ids = new List<int>();
    foreach (var _ in Enumerable.Range(0, 4))
    {
      var orderId = await CreateOrderAsync(personId);
      ids.Add(await ConfirmAsync(orderId));
      await DeliverAsync(orderId);
    }

    var url = $"/Invoices/{ids[1]}/ElectronicReceipt";
    TaxAuthority.Behaviours[NumberOf(ids[1])] = FakeTaxAuthority.Behaviour.FindMistakes;
    foreach (var id in ids.Take(3)) await PostAsync($"/Invoices/{id}/ElectronicReceipt");
    await PostAsync($"{url}/Refresh");
    var invalid = (await GetInvoiceAsync(ids[1])).ElectronicReceipt!;
    invalid.Status.ShouldBe("Invalid");
    invalid.Error.ShouldBe("Unknown item code");
    invalid.PublicUrl.ShouldBeNull();
    (await GetInvoicesAsync("?only_receipt_problems=true")).Items.ShouldContain(i => i.Id == ids[1]);

    // Someone has to correct it, so it isn't sent again by itself.
    await SendDueReceiptsAsync();
    TaxAuthority.ReceiptsOf(NumberOf(ids[1])).Count.ShouldBe(1);

    // Refused before it was taken in.
    TaxAuthority.Behaviours[NumberOf(ids[1])] = FakeTaxAuthority.Behaviour.Refuse;
    (await ErrorOfAsync(await _client.PostAsync(url, null, _ct))).ShouldBe("einvoice.refused");
    TaxAuthority.Behaviours.TryRemove(NumberOf(ids[1]), out _);
    await PostAsync(url);

    var first = HeaderOf(ids[0]);
    var corrected = TaxAuthority.ReceiptsOf(NumberOf(ids[1]));
    corrected.Count.ShouldBe(2);
    corrected.Select(r => r.GetProperty("header").GetProperty("previousUUID").GetString())
      .ShouldBe([Uuid(first), Uuid(first)]);
    corrected[1].GetProperty("header").GetProperty("referenceOldUUID").GetString()!.Length.ShouldBe(64);
    HeaderOf(ids[2]).GetProperty("previousUUID").GetString()
      .ShouldBe(corrected[0].GetProperty("header").GetProperty("uuid").GetString());
    HeaderOf(ids[3]).GetProperty("previousUUID").GetString().ShouldBe(Uuid(HeaderOf(ids[2])));

    JsonElement HeaderOf(int invoiceId) => TaxAuthority.ReceiptsOf(NumberOf(invoiceId))[0].GetProperty("header");
    static string? Uuid(JsonElement header) => header.GetProperty("uuid").GetString();
  }

  [Fact]
  public async Task OnlySalesToPersonsGetAReceipt()
  {
    var personId = await CreateCustomerAsync("Individual");
    var sentId = await CreateOrderAsync(personId);
    var sentInvoiceId = await ConfirmAsync(sentId);
    await PostAsync($"/Invoices/{sentInvoiceId}/ElectronicInvoice");
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{sentInvoiceId}/ElectronicReceipt", null, _ct)))
      .ShouldBe("receipt.turned_off");

    await PutAsync("/Tax/Profile", Profile(issuesReceipts: true));
    await DeliverAsync(sentId);
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{sentInvoiceId}/ElectronicReceipt", null, _ct)))
      .ShouldBe("receipt.has_einvoice");

    var businessOrderId = await CreateOrderAsync(await CreateBusinessAsync());
    var businessId = await ConfirmAsync(businessOrderId);
    await DeliverAsync(businessOrderId);
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{businessId}/ElectronicReceipt", null, _ct)))
      .ShouldBe("receipt.not_for_person");
    await PostAsync($"/Invoices/{businessId}/ElectronicInvoice");

    // 100,000 is below the limit for receipts, and 150,000 is on it.
    var largeOrderId = await CreateOrderAsync(personId, copies: 1000);
    var largeId = await ConfirmAsync(largeOrderId);
    await DeliverAsync(largeOrderId);
    await PostAsync($"/Invoices/{largeId}/ElectronicReceipt");
    var tooLargeOrderId = await CreateOrderAsync(personId, copies: 1000, shippingFee: 50_000);
    var tooLargeId = await ConfirmAsync(tooLargeOrderId);
    await DeliverAsync(tooLargeOrderId);
    (await ErrorOfAsync(await _client.PostAsync($"/Invoices/{tooLargeId}/ElectronicReceipt", null, _ct)))
      .ShouldBe("einvoice.national_id_needed");

    await SendDueReceiptsAsync();
    TaxAuthority.Receipts.Select(r => r.GetProperty("header").GetProperty("receiptNumber").GetString())
      .ShouldNotContain(number => number == NumberOf(sentInvoiceId) || number == NumberOf(businessId)
        || number == NumberOf(tooLargeId));
  }

  private Task SendDueReceiptsAsync() => fixture.Factory.Services.GetServices<IHostedService>()
    .OfType<ElectronicReceiptSender>().Single().SendDueAsync(TimeSpan.Zero, _ct);

  private Task<BookStore.UseCases.PagedResult<InvoiceSummaryDto>> GetInvoicesAsync(string query) =>
    GetAsync<BookStore.UseCases.PagedResult<InvoiceSummaryDto>>($"/Invoices{query}");

  private static object Profile(string registrationNumber = "123456789", bool issuesReceipts = false) => new
  {
    chargesVat = true,
    standardRate = 14,
    isShippingVatable = false,
    companyName = "شركة التوزيع",
    registrationNumber,
    branchId = "0",
    activityCode = "4761",
    governorate = "القاهرة",
    city = "وسط البلد",
    street = "شارع الصحافة",
    buildingNumber = "6",
    bookItemCode = "EG-123456789-BOOK",
    shippingItemCode = "EG-123456789-SHIP",
    nationalIdThreshold = 50000,
    issuesReceipts
  };

  private static object Address(string type, string taxId, string country) => new
  {
    type,
    taxId,
    country,
    governorate = "الجيزة",
    city = "الدقي",
    street = "شارع التحرير",
    buildingNumber = "1"
  };

  private static string NumberOf(int invoiceId) => $"INV-{invoiceId:D6}";

  private static decimal SalesOf(VatReportDto report, string treatment) =>
    report.Rows.Where(r => r.Treatment == treatment).Sum(r => r.Sales);

  private Task<InvoiceDto> GetInvoiceAsync(int id) => GetAsync<InvoiceDto>($"/Invoices/{id}");

  private Task<VatReportDto> GetVatReportAsync()
  {
    var from = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd");
    var to = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd");
    return GetAsync<VatReportDto>($"/Tax/VatReport?from={from}&to={to}");
  }

  private Task<int> CreateCustomerAsync(string type) =>
    CreateAsync("/Customers", new { name = "عميل", type, address = "الجيزة" });

  private async Task<int> CreateBusinessAsync()
  {
    var id = await CreateCustomerAsync("Bookstore");
    await PutAsync($"/Customers/{id}/TaxDetails", Address("Business", "987654321", "EG"));
    return id;
  }

  /// <summary>Books for 100 EGP each and one pack of pens for 50 EGP.</summary>
  private async Task<int> CreateOrderAsync(int customerId, int copies = 2, decimal shippingFee = 0, string currency = "EGP")
  {
    var publisherId = await CreateAsync("/Publishers", new { name = "دار النشر" });
    var bookId = await CreateAsync("/Books", new { title = "كتاب \"تجريبي\"", publisherId, price = 100, stockQuantity = 1000 });
    var pensId = await CreateAsync("/Books",
      new { title = "أقلام", publisherId, price = 50, stockQuantity = 10, isVatable = true, itemCode = "6221234567890" });
    return await CreateAsync("/Orders", new
    {
      customerId,
      currency,
      shippingFee,
      items = new[] { new { bookId, quantity = copies }, new { bookId = pensId, quantity = 1 } }
    });
  }

  private async Task<ReturnDto> GetReturnAsync(int orderId) =>
    (await GetAsync<OrderDto>($"/Orders/{orderId}")).Returns.Single();

  private async Task DeliverAsync(int orderId)
  {
    var shipmentId = await CreateAsync($"/Orders/{orderId}/Shipments", new { });
    await PostAsync($"/Shipments/{shipmentId}/Ship", new { carrier = "البريد المصري" });
    await PostAsync($"/Shipments/{shipmentId}/Deliver");
  }

  /// <summary>Delivers the confirmed order, and takes back one book and the pens.</summary>
  private async Task<int> ReturnOneOfEachAsync(int orderId)
  {
    await DeliverAsync(orderId);

    var order = await GetAsync<OrderDto>($"/Orders/{orderId}");
    var bookId = order.Lines.Single(l => l.Vat == 0).BookId;
    var pensId = order.Lines.Single(l => l.Vat > 0).BookId;
    var returnId = await CreateAsync($"/Orders/{orderId}/Returns", new
    {
      reason = "Unsold",
      items = new[] { new { bookId, quantity = 1 }, new { bookId = pensId, quantity = 1 } }
    });
    await PostAsync($"/Returns/{returnId}/Receive", new
    {
      items = new[] { new { bookId, restocked = 1, damaged = 0 }, new { bookId = pensId, restocked = 0, damaged = 1 } }
    });
    return returnId;
  }

  private Task<int> ConfirmAsync(int orderId) => CreateAsync($"/Orders/{orderId}/Confirm");

  private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<T>(url, _ct))!;

  private async Task<int> CreateAsync(string url, object? body = null)
  {
    var response = body is null ? await _client.PostAsync(url, null, _ct) : await _client.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<CreatedResponse>(_ct))!.Id;
  }

  private async Task PostAsync(string url, object? body = null)
  {
    var response = body is null ? await _client.PostAsync(url, null, _ct) : await _client.PostAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

  private async Task PutAsync(string url, object body)
  {
    var response = await _client.PutAsJsonAsync(url, body, _ct);
    response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync(_ct));
  }

  private async Task<string?> ErrorOfAsync(HttpResponseMessage response)
  {
    response.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await response.Content.ReadAsStringAsync(_ct));
    return (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString();
  }
}
