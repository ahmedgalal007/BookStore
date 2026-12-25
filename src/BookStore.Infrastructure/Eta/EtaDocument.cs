using System.Text.Json.Serialization;

namespace BookStore.Infrastructure.Eta;

// The tax authority's Invoice v1.0, Credit Note v1.0 and their Export versions, without the optional parts that we don't use.
// https://sdk.invoicing.eta.gov.eg/documents/invoice-v1-0/

/// <param name="Issuer">The seller.</param>
/// <param name="Receiver">The buyer.</param>
/// <param name="DocumentType">i for an invoice, c for a credit note, ei and ec for exports.</param>
/// <param name="DocumentTypeVersion">1.0, or 0.9 without a signature.</param>
/// <param name="DateTimeIssued">In UTC.</param>
/// <param name="ServiceDeliveryDate">Only for exports, which must have it.</param>
/// <param name="TaxpayerActivityCode">What the seller does.</param>
/// <param name="InternalId">Our number.</param>
/// <param name="References">Only for a credit note: the tax authority's number for the invoice.</param>
/// <param name="InvoiceLines">The books and the shipping.</param>
/// <param name="TotalSalesAmount">Before the discount.</param>
/// <param name="TotalDiscountAmount">The discount.</param>
/// <param name="NetAmount">After the discount and before VAT.</param>
/// <param name="TaxTotals">The VAT.</param>
/// <param name="ExtraDiscountAmount">Always 0.</param>
/// <param name="TotalItemsDiscountAmount">Always 0.</param>
/// <param name="TotalAmount">With VAT.</param>
internal record EtaDocument(
  EtaParty Issuer,
  EtaParty Receiver,
  string DocumentType,
  string DocumentTypeVersion,
  string DateTimeIssued,
  string? ServiceDeliveryDate,
  string TaxpayerActivityCode,
  [property: JsonPropertyName("internalID")] string InternalId,
  IReadOnlyList<string>? References,
  IReadOnlyList<EtaLine> InvoiceLines,
  decimal TotalSalesAmount,
  decimal TotalDiscountAmount,
  decimal NetAmount,
  IReadOnlyList<EtaTaxTotal> TaxTotals,
  decimal ExtraDiscountAmount,
  decimal TotalItemsDiscountAmount,
  decimal TotalAmount);

/// <param name="Type">B for a business, P for a person, F for a foreign buyer.</param>
/// <param name="Id">The registration number, national ID or foreign VAT number.</param>
/// <param name="Name">The registered name.</param>
/// <param name="Address">Not needed for a person.</param>
internal record EtaParty(string Type, string? Id, string Name, EtaAddress? Address);

internal record EtaAddress(
  [property: JsonPropertyName("branchID")] string? BranchId,
  string Country,
  string Governate,
  string RegionCity,
  string Street,
  string BuildingNumber);

internal record EtaLine(
  string Description,
  string ItemType,
  string ItemCode,
  string UnitType,
  decimal Quantity,
  string InternalCode,
  EtaValue UnitValue,
  decimal SalesTotal,
  EtaDiscount Discount,
  decimal NetTotal,
  decimal ValueDifference,
  decimal TotalTaxableFees,
  decimal ItemsDiscount,
  IReadOnlyList<EtaTax> TaxableItems,
  decimal Total);

internal record EtaValue(string CurrencySold, [property: JsonPropertyName("amountEGP")] decimal AmountEgp,
  decimal? AmountSold, decimal? CurrencyExchangeRate);

/// <param name="Rate">
/// Always 0, which tells the tax authority to take the amount as it is. The invoice rounds each line to the
/// currency, so the amount is rarely an exact percentage.
/// </param>
/// <param name="Amount">In EGP.</param>
internal record EtaDiscount(decimal Rate, decimal Amount);

internal record EtaTax(string TaxType, decimal Amount, string SubType, decimal Rate);

internal record EtaTaxTotal(string TaxType, decimal Amount);
