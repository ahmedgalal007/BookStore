using System.Globalization;
using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Writes an invoice or a credit note as the tax authority's document. All its amounts are in EGP with five decimals, and it
/// recalculates them, so VAT here is the exact percentage and can differ from the printed invoice, which is
/// rounded to the currency, by a fraction of a piastre per line.
/// </summary>
internal static class EtaDocumentBuilder
{
  public const string Vat = "T1";
  public const string Each = "EA";
  public const string ShippingTitle = "شحن وتوصيل";
  public const string ShippingCode = "SHIPPING";
  private const string ExportInvoice = "ei";

  public static EtaDocument Build(ElectronicInvoiceData data, string version)
  {
    var (invoice, number, customer, profile, itemCodes) = data;

    var lines = invoice.Lines
      .Select(line => BuildLine(invoice, line.Title, itemCodes[line.BookId.Value], CodeOf(line.BookId),
        line.UnitPrice, line.Quantity, line.Total, line.VatTreatment, line.VatRate))
      .ToList();
    if (invoice.ShippingFee > 0)
    {
      lines.Add(BuildLine(invoice, ShippingTitle, profile.ShippingItemCode, ShippingCode, invoice.ShippingFee, 1,
        invoice.ShippingFee, invoice.ShippingVatTreatment, invoice.ShippingVatRate));
    }

    var isExport = customer.TaxDetails?.Type == TaxpayerType.Foreigner;
    return WithTotals(new EtaDocument(
      BuildIssuer(profile),
      BuildReceiver(customer),
      isExport ? ExportInvoice : "i",
      version,
      Format(invoice.IssuedAtUtc),
      isExport ? BusinessCalendar.DayOf(invoice.IssuedAtUtc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
      profile.ActivityCode,
      number,
      References: null,
      lines,
      0, 0, 0, [], 0, 0, 0));
  }

  /// <summary>
  /// The invoice as it was sent, with only the copies that came back. The tax authority refuses a credit note
  /// that differs from its invoice in anything but quantities and amounts, so the company's and the customer's
  /// newer details are not used.
  /// </summary>
  public static EtaDocument BuildCreditNote(ElectronicCreditNoteData data, string version)
  {
    var invoice = EtaSerializer.FromJson<EtaDocument>(data.InvoiceContent);
    var lines = data.Return.Lines
      .Where(line => line.ReceivedQuantity > 0)
      .Select(line => BuildCreditLine(invoice.InvoiceLines.Single(l => l.InternalCode == CodeOf(line.BookId)),
        line.ReceivedQuantity, line.Credit))
      .ToList();

    return WithTotals(invoice with
    {
      DocumentType = invoice.DocumentType == ExportInvoice ? "ec" : "c",
      DocumentTypeVersion = version,
      DateTimeIssued = Format(data.Return.ReceivedAtUtc!.Value),
      InternalId = data.Number,
      References = [data.InvoiceUuid],
      InvoiceLines = lines
    });
  }

  private static EtaLine BuildCreditLine(EtaLine sold, int quantity, decimal credit)
  {
    var price = sold.UnitValue.AmountSold ?? sold.UnitValue.AmountEgp;
    var exchangeRate = sold.UnitValue.CurrencyExchangeRate ?? 1;

    // The discount is rounded up, so that all credit notes of an invoice together never exceed it.
    var sales = Round(sold.UnitValue.AmountEgp * quantity);
    var discount = Math.Clamp(
      Math.Round((price * quantity - credit) * exchangeRate, 5, MidpointRounding.ToPositiveInfinity), 0, sales);
    var net = sales - discount;
    var taxes = sold.TaxableItems.Select(tax => tax with { Amount = Round(net * tax.Rate / 100) }).ToList();

    return sold with
    {
      Quantity = quantity,
      SalesTotal = sales,
      Discount = new EtaDiscount(0, discount),
      NetTotal = net,
      TaxableItems = taxes,
      Total = net + taxes.Sum(tax => tax.Amount)
    };
  }

  private static EtaDocument WithTotals(EtaDocument document)
  {
    var lines = document.InvoiceLines;
    return document with
    {
      TotalSalesAmount = lines.Sum(line => line.SalesTotal),
      TotalDiscountAmount = lines.Sum(line => line.Discount.Amount),
      NetAmount = lines.Sum(line => line.NetTotal),
      TaxTotals = lines.SelectMany(line => line.TaxableItems)
        .GroupBy(tax => tax.TaxType)
        .Select(group => new EtaTaxTotal(group.Key, group.Sum(tax => tax.Amount)))
        .ToList(),
      TotalAmount = lines.Sum(line => line.Total)
    };
  }

  private static EtaLine BuildLine(Invoice invoice, string description, string itemCode, string internalCode,
    decimal unitPrice, int quantity, decimal totalAfterDiscount, VatTreatment treatment, decimal vatRate)
  {
    var isEgp = invoice.Currency == Currency.Base;
    var exchangeRate = Round(invoice.ExchangeRate);
    var unitPriceEgp = isEgp ? unitPrice : Round(unitPrice * exchangeRate);

    var sales = Round(unitPriceEgp * quantity);
    var discount = Math.Clamp(
      Round((unitPrice * quantity - totalAfterDiscount) * (isEgp ? 1 : exchangeRate)), 0, sales);
    var net = sales - discount;
    var vat = Round(net * vatRate / 100);

    return new EtaLine(
      Clean(description),
      TypeOf(itemCode),
      itemCode,
      Each,
      quantity,
      internalCode,
      new EtaValue(invoice.Currency.Name, unitPriceEgp, isEgp ? null : unitPrice, isEgp ? null : exchangeRate),
      sales,
      new EtaDiscount(0, discount),
      net,
      ValueDifference: 0,
      TotalTaxableFees: 0,
      ItemsDiscount: 0,
      SubTypeOf(treatment) is { } subType ? [new EtaTax(Vat, vat, subType, vatRate)] : [],
      net + vat);
  }

  private static EtaParty BuildIssuer(TaxProfile profile) =>
    new("B", profile.RegistrationNumber, Clean(profile.CompanyName),
      BuildAddress(profile.Address, CustomerTaxDetails.Egypt, profile.BranchId));

  private static EtaParty BuildReceiver(Customer customer)
  {
    if (customer.TaxDetails is not { } details) return new EtaParty("P", null, Clean(customer.Name), null);

    var type = details.Type == TaxpayerType.Business ? "B" : details.Type == TaxpayerType.Person ? "P" : "F";
    var address = details.Address.IsComplete ? BuildAddress(details.Address, details.Country, null) : null;
    return new EtaParty(type, details.TaxId is null ? null : Clean(details.TaxId), Clean(customer.Name), address);
  }

  public static EtaAddress BuildAddress(PostalAddress address, string country, string? branchId) =>
    new(branchId, country, Clean(address.Governorate), Clean(address.City), Clean(address.Street),
      Clean(address.BuildingNumber));

  // https://sdk.invoicing.eta.gov.eg/codes/tax-types/
  public static string? SubTypeOf(VatTreatment treatment) =>
    treatment == VatTreatment.Standard ? "V009"
      : treatment == VatTreatment.Exempt ? "V003"
      : treatment == VatTreatment.Export ? "V001"
      : null;

  public static string TypeOf(string itemCode) => ItemCode.IsOwnCode(itemCode) ? "EGS" : "GS1";

  /// <summary>Also how a credit note finds the book's line on the invoice.</summary>
  public static string CodeOf(BookId bookId) => $"BOOK-{bookId.Value}";

  public static string Format(DateTime utc) =>
    utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

  public static decimal Round(decimal amount) => Math.Round(amount, 5, MidpointRounding.AwayFromZero);

  /// <summary>
  /// The published signing rules don't say how to treat quotes, backslashes and line breaks inside a text, so
  /// the document has none, and there is only one way to read it.
  /// </summary>
  public static string Clean(string text) => string.Concat(text.Select(c =>
    c == '"' ? '\'' : c == '\\' ? '/' : char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c));
}
