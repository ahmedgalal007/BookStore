using System.Globalization;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Writes an invoice as the tax authority's document. All its amounts are in EGP with five decimals, and it
/// recalculates them, so VAT here is the exact percentage and can differ from the printed invoice, which is
/// rounded to the currency, by a fraction of a piastre per line.
/// </summary>
internal static class EtaDocumentBuilder
{
  private const string Vat = "T1";
  private const string Each = "EA";

  public static EtaDocument Build(ElectronicInvoiceData data, string version)
  {
    var (invoice, number, customer, profile, itemCodes) = data;

    var lines = invoice.Lines
      .Select(line => BuildLine(invoice, line.Title, itemCodes[line.BookId.Value], $"BOOK-{line.BookId.Value}",
        line.UnitPrice, line.Quantity, line.Total, line.VatTreatment, line.VatRate))
      .ToList();
    if (invoice.ShippingFee > 0)
    {
      lines.Add(BuildLine(invoice, "شحن وتوصيل", profile.ShippingItemCode, "SHIPPING", invoice.ShippingFee, 1,
        invoice.ShippingFee, invoice.ShippingVatTreatment, invoice.ShippingVatRate));
    }

    var taxTotals = lines.SelectMany(line => line.TaxableItems)
      .GroupBy(tax => tax.TaxType)
      .Select(group => new EtaTaxTotal(group.Key, group.Sum(tax => tax.Amount)))
      .ToList();

    return new EtaDocument(
      BuildIssuer(profile),
      BuildReceiver(customer),
      customer.TaxDetails?.Type == TaxpayerType.Foreigner ? "ei" : "i",
      version,
      invoice.IssuedAtUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
      profile.ActivityCode,
      number,
      lines,
      lines.Sum(line => line.SalesTotal),
      lines.Sum(line => line.Discount.Amount),
      lines.Sum(line => line.NetTotal),
      taxTotals,
      ExtraDiscountAmount: 0,
      TotalItemsDiscountAmount: 0,
      lines.Sum(line => line.Total));
  }

  private static EtaLine BuildLine(Invoice invoice, string description, string itemCode, string internalCode,
    decimal unitPrice, int quantity, decimal totalAfterDiscount, VatTreatment treatment, decimal vatRate)
  {
    var isEgp = invoice.Currency == Currency.Base;
    var exchangeRate = Round(invoice.ExchangeRate);
    var unitPriceEgp = isEgp ? unitPrice : Round(unitPrice * exchangeRate);

    var sales = Round(unitPriceEgp * quantity);
    var discount = Math.Min(sales, Round((unitPrice * quantity - totalAfterDiscount) * (isEgp ? 1 : exchangeRate)));
    var net = sales - discount;
    var vat = Round(net * vatRate / 100);

    return new EtaLine(
      Clean(description),
      ItemCode.IsOwnCode(itemCode) ? "EGS" : "GS1",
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

  private static EtaAddress BuildAddress(PostalAddress address, string country, string? branchId) =>
    new(branchId, country, Clean(address.Governorate), Clean(address.City), Clean(address.Street),
      Clean(address.BuildingNumber));

  // https://sdk.invoicing.eta.gov.eg/codes/tax-types/
  private static string? SubTypeOf(VatTreatment treatment) =>
    treatment == VatTreatment.Standard ? "V009"
      : treatment == VatTreatment.Exempt ? "V003"
      : treatment == VatTreatment.Export ? "V001"
      : null;

  private static decimal Round(decimal amount) => Math.Round(amount, 5, MidpointRounding.AwayFromZero);

  /// <summary>
  /// The published signing rules don't say how to treat quotes, backslashes and line breaks inside a text, so
  /// the document has none, and there is only one way to read it.
  /// </summary>
  private static string Clean(string text) => string.Concat(text.Select(c =>
    c == '"' ? '\'' : c == '\\' ? '/' : char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c));
}
