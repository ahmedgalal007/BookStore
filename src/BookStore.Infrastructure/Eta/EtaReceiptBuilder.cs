using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.ElectronicInvoices;
using static BookStore.Infrastructure.Eta.EtaDocumentBuilder;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Writes the receipt of a sale or a return. Its amounts are in the currency of the sale, with five decimals. The tax
/// authority recalculates them, as in <see cref="EtaDocumentBuilder"/>.
/// </summary>
internal static class EtaReceiptBuilder
{
  private const string Discount = "خصم";

  public static EtaReceipt Build(SaleReceiptData data, ReceiptHeader header)
  {
    var (invoice, orderNumber, customer, profile, itemCodes) = data;

    var lines = invoice.Lines
      .Select(line => BuildLine(line.Title, itemCodes[line.BookId.Value], CodeOf(line.BookId), line.UnitPrice,
        line.Quantity, line.Total, line.VatTreatment, line.VatRate))
      .ToList();
    if (invoice.ShippingFee > 0)
    {
      lines.Add(BuildLine(ShippingTitle, profile.ShippingItemCode, ShippingCode, invoice.ShippingFee, 1,
        invoice.ShippingFee, invoice.ShippingVatTreatment, invoice.ShippingVatRate));
    }

    return Finish(new EtaReceipt(
      WithNumbers(new EtaReceiptHeader("", "", "", "", null, "", invoice.Currency.Name,
        invoice.Currency == Currency.Base ? null : Round(invoice.ExchangeRate), orderNumber), header),
      new EtaReceiptType("s", "1.2"),
      new EtaSeller(profile.RegistrationNumber, Clean(profile.CompanyName), profile.BranchId,
        BuildAddress(profile.Address, CustomerTaxDetails.Egypt, null), Clean(header.Position.DeviceSerialNumber),
        profile.ActivityCode),
      new EtaBuyer("P", customer.TaxDetails?.TaxId, Clean(customer.Name)),
      lines,
      0, 0, 0, 0, 0, 0, [],
      PaymentMethodOf(invoice),
      0));
  }

  /// <summary>The sale's receipt as it was sent, with only the copies that came back.</summary>
  public static EtaReceipt BuildReturn(ReturnReceiptData data, ReceiptHeader header)
  {
    var sale = EtaSerializer.FromJson<EtaReceipt>(data.SaleContent);
    return Finish(sale with
    {
      Header = WithNumbers(sale.Header with { Uuid = "", ReferenceUuid = data.SaleUuid }, header),
      DocumentType = sale.DocumentType with { ReceiptType = "r" },
      Seller = sale.Seller with { DeviceSerialNumber = Clean(header.Position.DeviceSerialNumber) },
      ItemData = data.Return.Lines
        .Where(line => line.ReceivedQuantity > 0)
        .Select(line => BuildReturnLine(sale.ItemData.Single(l => l.InternalCode == CodeOf(line.BookId)),
          line.ReceivedQuantity, line.Credit))
        .ToList()
    });
  }

  /// <summary>
  /// A link to the receipt on the tax authority's website, with the total and the seller for whoever scans it.
  /// https://sdk.invoicing.eta.gov.eg/receiptissuancefaq/
  /// </summary>
  public static string PublicUrl(EtaReceipt receipt, Uri portal) =>
    new Uri(portal, $"/receipts/search/{receipt.Header.Uuid}/share/{receipt.Header.DateTimeIssued}")
    + string.Create(CultureInfo.InvariantCulture,
      $"#Total:{receipt.TotalAmount:0.#####},IssuerRIN:{receipt.Seller.Rin}");

  private static EtaReceiptHeader WithNumbers(EtaReceiptHeader receipt, ReceiptHeader header) => receipt with
  {
    DateTimeIssued = Format(header.IssuedAtUtc),
    ReceiptNumber = header.Number,
    PreviousUuid = header.Position.PreviousReceiptUuid,
    ReferenceOldUuid = header.ReplacedUuid ?? ""
  };

  private static EtaReceiptLine BuildLine(string description, string itemCode, string internalCode, decimal unitPrice,
    int quantity, decimal net, VatTreatment treatment, decimal vatRate)
  {
    var line = new EtaReceiptLine(internalCode, Clean(description), TypeOf(itemCode), itemCode, Each, quantity,
      unitPrice, 0, 0, 0, null, SubTypeOf(treatment) is { } subType ? [new EtaTax(Vat, 0, subType, vatRate)] : null);
    return WithAmounts(line, quantity, net);
  }

  private static EtaReceiptLine BuildReturnLine(EtaReceiptLine sold, int quantity, decimal credit) =>
    WithAmounts(sold, quantity, credit);

  /// <param name="line">The line, with its price and the kind of its VAT.</param>
  /// <param name="quantity">Copies sold or returned.</param>
  /// <param name="net">What they cost after the discount and before VAT.</param>
  private static EtaReceiptLine WithAmounts(EtaReceiptLine line, int quantity, decimal net)
  {
    var sales = Round(line.UnitPrice * quantity);

    // Rounding can credit a fraction more than the price, and a discount can't be negative.
    var discount = Math.Clamp(sales - net, 0, sales);
    var netSale = sales - discount;
    var taxes = line.TaxableItems?.Select(tax => tax with { Amount = Round(netSale * tax.Rate / 100) }).ToList();

    return line with
    {
      Quantity = quantity,
      TotalSale = sales,
      CommercialDiscountData = discount > 0 ? [new EtaReceiptDiscount(discount, Discount)] : null,
      NetSale = netSale,
      TaxableItems = taxes,
      Total = netSale + (taxes?.Sum(tax => tax.Amount) ?? 0)
    };
  }

  /// <summary>Adds up the lines, and then works out the number of the receipt from everything on it.</summary>
  private static EtaReceipt Finish(EtaReceipt receipt)
  {
    var lines = receipt.ItemData;
    var complete = receipt with
    {
      TotalSales = lines.Sum(line => line.TotalSale),
      TotalCommercialDiscount = lines.Sum(line => line.TotalSale - line.NetSale),
      NetAmount = lines.Sum(line => line.NetSale),
      TotalAmount = lines.Sum(line => line.Total),
      TaxTotals = lines.SelectMany(line => line.TaxableItems ?? [])
        .GroupBy(tax => tax.TaxType)
        .Select(group => new EtaTaxTotal(group.Key, group.Sum(tax => tax.Amount)))
        .ToList()
    };
    return complete with { Header = complete.Header with { Uuid = UuidOf(complete) } };
  }

  private static string UuidOf(EtaReceipt receiptWithoutUuid) => Convert.ToHexStringLower(SHA256.HashData(
    Encoding.UTF8.GetBytes(EtaSerializer.ToCanonicalText(EtaSerializer.ToJson(receiptWithoutUuid)))));

  /// <summary>How most of it was paid. An order that isn't paid yet is paid in cash on delivery.</summary>
  // https://sdk.invoicing.eta.gov.eg/codes/payment-methods/
  private static string PaymentMethodOf(Invoice invoice)
  {
    var method = invoice.Payments
      .GroupBy(payment => payment.Method)
      .OrderByDescending(group => group.Sum(payment => payment.Amount))
      .FirstOrDefault(group => group.Sum(payment => payment.Amount) > 0)?.Key ?? PaymentMethod.Cash;
    return method == PaymentMethod.Cash ? "C" : method == PaymentMethod.Card ? "V" : "O";
  }
}
