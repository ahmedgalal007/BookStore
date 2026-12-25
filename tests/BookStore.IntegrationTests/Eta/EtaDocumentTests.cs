using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.Infrastructure.Eta;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.IntegrationTests.Eta;

public class EtaDocumentTests
{
  [Fact]
  public void CanonicalText_RepeatsTheNameOfAListForEachItem() =>
    EtaSerializer.ToCanonicalText("""{"issuer":{"name":"شركة"},"items":[{"qty":2},{"qty":1.5}],"empty":[]}""")
      .ShouldBe("\"ISSUER\"\"NAME\"\"شركة\"\"ITEMS\"\"ITEMS\"\"QTY\"\"2\"\"ITEMS\"\"QTY\"\"1.5\"\"EMPTY\"");

  [Theory]
  [InlineData(33.33, 15, "EGP", 1)]
  [InlineData(33.333, 0, "EGP", 1)]
  [InlineData(1.075, 12.5, "KWD", 157.123456)]
  [InlineData(100, 100, "EGP", 1)]
  public void Amounts_AddUpTheWayTheTaxAuthorityAddsThem(decimal price, decimal discount, string currency, decimal rate)
  {
    var document = Build(price, discount, currency, rate);

    foreach (var line in document.InvoiceLines)
    {
      line.SalesTotal.ShouldBe(Round(line.Quantity * line.UnitValue.AmountEgp));
      line.NetTotal.ShouldBe(line.SalesTotal - line.Discount.Amount);
      line.NetTotal.ShouldBeGreaterThanOrEqualTo(0);
      var tax = line.TaxableItems.Single();
      tax.Amount.ShouldBe(Round(line.NetTotal * tax.Rate / 100));
      line.Total.ShouldBe(line.NetTotal + tax.Amount);
    }

    document.NetAmount.ShouldBe(document.TotalSalesAmount - document.TotalDiscountAmount);
    document.TotalAmount.ShouldBe(document.NetAmount + document.TaxTotals.Single().Amount);
  }

  [Theory]
  [InlineData(33.33, 15, "EGP", 1)]
  [InlineData(33.333, 0, "EGP", 1)]
  [InlineData(1.075, 12.5, "KWD", 157.12346)]
  [InlineData(100, 100, "EGP", 1)]
  public void CreditNotes_ForACopyEachNeverExceedTheInvoice(decimal price, decimal discount, string currency, decimal rate)
  {
    var data = CreateData(price, discount, currency, rate);
    var sent = EtaSerializer.ToJson(EtaDocumentBuilder.Build(data, "1.0"));
    var invoice = EtaSerializer.FromJson<EtaDocument>(sent);
    var sold = invoice.InvoiceLines[0];

    var notes = Enumerable.Range(1, 3).Select(id =>
    {
      var customerReturn = new CustomerReturn(data.Invoice, [new(BookId.From(1), 1)], ReturnReason.Unsold, null,
        DateTime.UtcNow) { Id = CustomerReturnId.From(id) };
      customerReturn.Receive([new(BookId.From(1), 1, 0)], data.Invoice, DateTime.UtcNow).IsSuccess.ShouldBeTrue();
      return EtaDocumentBuilder.BuildCreditNote(
        new ElectronicCreditNoteData(customerReturn, $"RET-{id}", "UUID", sent), "1.0");
    }).ToList();

    foreach (var note in notes)
    {
      var line = note.InvoiceLines.Single();
      line.UnitValue.ShouldBe(sold.UnitValue);
      (line.ItemCode, line.Description, line.InternalCode).ShouldBe((sold.ItemCode, sold.Description, sold.InternalCode));
      line.Discount.Amount.ShouldBeGreaterThanOrEqualTo(0);
      line.NetTotal.ShouldBe(line.SalesTotal - line.Discount.Amount);
      line.TaxableItems.Single().Amount.ShouldBe(Round(line.NetTotal * 14 / 100));
      note.TotalAmount.ShouldBe(line.Total);
      note.References.ShouldBe(["UUID"]);
    }

    var difference = sold.NetTotal - notes.Sum(note => note.NetAmount);
    difference.ShouldBeInRange(0, 0.02m);
  }

  [Theory]
  [InlineData(33.33, 15, "EGP", 1)]
  [InlineData(33.333, 0, "EGP", 1)]
  [InlineData(1.075, 12.5, "KWD", 157.12346)]
  [InlineData(100, 100, "EGP", 1)]
  public void Receipts_AddUpAndReturnsNeverExceedTheSale(decimal price, decimal discount, string currency, decimal rate)
  {
    // Attributes hold no decimals, so these arrive with the noise of a double.
    (price, rate) = (Round(price), Round(rate));
    var data = CreateData(price, discount, currency, rate);
    var sale = EtaReceiptBuilder.Build(
      new SaleReceiptData(data.Invoice, "ORD-000001", data.Customer, data.Profile, data.ItemCodes),
      new ReceiptHeader("INV-000001", DateTime.UtcNow, new ReceiptPosition("POS-1", 1, ""), null));
    CheckAmounts(sale);
    sale.Header.ExchangeRate.ShouldBe(currency == "EGP" ? null : rate);
    sale.Header.PreviousUuid.ShouldBeEmpty();
    sale.TotalAmount.ShouldBeInRange(data.Invoice.Total - 0.01m, data.Invoice.Total + 0.01m);

    var customerReturn = new CustomerReturn(data.Invoice, [new(BookId.From(1), 1)], ReturnReason.Unsold, null,
      DateTime.UtcNow);
    customerReturn.Receive([new(BookId.From(1), 1, 0)], data.Invoice, DateTime.UtcNow).IsSuccess.ShouldBeTrue();
    var returned = EtaReceiptBuilder.BuildReturn(
      new ReturnReceiptData(customerReturn, sale.Header.Uuid, EtaSerializer.ToJson(sale)),
      new ReceiptHeader("RET-000001", DateTime.UtcNow, new ReceiptPosition("POS-1", 2, sale.Header.Uuid), null));
    CheckAmounts(returned);
    returned.Header.ReferenceUuid.ShouldBe(sale.Header.Uuid);
    returned.Header.Uuid.ShouldNotBe(sale.Header.Uuid);
    returned.ItemData.Single().UnitPrice.ShouldBe(sale.ItemData[0].UnitPrice);
    (returned.NetAmount * 3).ShouldBeInRange(0, sale.ItemData[0].NetSale + 0.02m);

    static void CheckAmounts(EtaReceipt receipt)
    {
      foreach (var line in receipt.ItemData)
      {
        line.TotalSale.ShouldBe(Round(line.Quantity * line.UnitPrice));
        var lineDiscount = line.CommercialDiscountData?.Single().Amount ?? 0;
        lineDiscount.ShouldBeGreaterThanOrEqualTo(0);
        line.NetSale.ShouldBe(line.TotalSale - lineDiscount);
        var tax = line.TaxableItems!.Single();
        tax.Amount.ShouldBe(Round(line.NetSale * tax.Rate / 100));
        line.Total.ShouldBe(line.NetSale + tax.Amount);
      }

      receipt.NetAmount.ShouldBe(receipt.TotalSales - receipt.TotalCommercialDiscount);
      receipt.TotalAmount.ShouldBe(receipt.NetAmount + receipt.TaxTotals.Single().Amount);
      receipt.Header.Uuid.ShouldMatch("^[0-9a-f]{64}$");
    }
  }

  [Fact]
  public void Json_HasPlainNumbersAndNoTextThatCouldBeReadInTwoWays()
  {
    var json = EtaSerializer.ToJson(Build(33.33m, 15, "EGP", 1));

    json.ShouldContain("\"quantity\":3,");
    json.ShouldContain("\"netTotal\":84.99,");
    json.ShouldContain("\"description\":\"كتاب 'أول' /\"");
    json.ShouldNotContain("null");
  }

  [Fact]
  public void Signature_HasWhatTheSignatureAuthorityAsksFor()
  {
    using var key = RSA.Create(2048);
    using var certificate = new CertificateRequest("CN=Test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
      .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

    var signature = EtaSigner.Sign("\"A\"\"1\"", certificate, DateTimeOffset.UtcNow);

    var message = new SignedCms(new ContentInfo(Encoding.UTF8.GetBytes("\"A\"\"1\"")), detached: true);
    message.Decode(Convert.FromBase64String(signature));
    message.CheckSignature(verifySignatureOnly: true);
    message.Version.ShouldBe(3);
    var decoded = new SignedCms();
    decoded.Decode(Convert.FromBase64String(signature));
    decoded.ContentInfo.Content.ShouldBeEmpty();
    decoded.ContentInfo.ContentType.Value.ShouldBe("1.2.840.113549.1.7.5");
    message.Certificates.Count.ShouldBe(1);
    var signer = message.SignerInfos.Cast<SignerInfo>().Single();
    signer.DigestAlgorithm.Value.ShouldBe("2.16.840.1.101.3.4.2.1");
    signer.SignedAttributes.Cast<CryptographicAttributeObject>().Select(a => a.Oid.Value).ShouldBe(
      ["1.2.840.113549.1.9.3", "1.2.840.113549.1.9.4", "1.2.840.113549.1.9.5", "1.2.840.113549.1.9.16.2.47"],
      ignoreOrder: true);
  }

  private static decimal Round(decimal amount) => Math.Round(amount, 5, MidpointRounding.AwayFromZero);

  private static EtaDocument Build(decimal price, decimal discount, string currencyCode, decimal rate) =>
    EtaDocumentBuilder.Build(CreateData(price, discount, currencyCode, rate), "1.0");

  private static ElectronicInvoiceData CreateData(decimal price, decimal discount, string currencyCode, decimal rate)
  {
    var currency = Currency.FromName(currencyCode);
    var profile = new TaxProfile();
    profile.SetVat(true, 14, isShippingVatable: true);
    profile.SetCompany("شركة", "123456789", "0", "4761", PostalAddress.From("القاهرة", "وسط البلد", "شارع", "6"));
    profile.SetElectronicInvoicing("EG-123456789-BOOK", "EG-123456789-SHIP", 50_000);

    var customer = new Customer("عميل", CustomerType.Individual) { Id = CustomerId.From(1) };
    var book = new Book("كتاب \"أول\" \\", PublisherId.From(1), price, currency) { Id = BookId.From(1) };
    book.SetTax(isVatable: true, null).IsSuccess.ShouldBeTrue();

    var order = new Order(customer.Id, currency, rate, discount, 10, "القاهرة", null, DateTime.UtcNow)
    {
      Id = OrderId.From(1)
    };
    order.AddLine(book, price, 3).IsSuccess.ShouldBeTrue();
    order.ApplyVat(profile.RulesFor(customer), [book]).IsSuccess.ShouldBeTrue();
    order.Confirm();

    return new ElectronicInvoiceData(new Invoice(order, DateTime.UtcNow) { Id = InvoiceId.From(1) }, "INV-000001",
      customer, profile, new Dictionary<int, string> { [1] = "EG-123456789-BOOK" });
  }
}
