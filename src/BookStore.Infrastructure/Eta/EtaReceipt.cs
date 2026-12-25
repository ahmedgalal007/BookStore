using System.Text.Json.Serialization;

namespace BookStore.Infrastructure.Eta;

// The tax authority's Receipt v1.2 and Return Receipt v1.2, without the optional parts that we don't use.
// https://sdk.invoicing.eta.gov.eg/documents/receipt-v1-2/
// https://sdk.invoicing.eta.gov.eg/documents/return-receipt-v1-2/

/// <param name="Header">Numbers and dates.</param>
/// <param name="DocumentType">A sale or a return.</param>
/// <param name="Seller">The company and its point of sale.</param>
/// <param name="Buyer">The person.</param>
/// <param name="ItemData">The books and the shipping.</param>
/// <param name="TotalSales">Before the discount.</param>
/// <param name="TotalCommercialDiscount">The discount.</param>
/// <param name="TotalItemsDiscount">Always 0.</param>
/// <param name="NetAmount">After the discount and before VAT.</param>
/// <param name="FeesAmount">Always 0. Reserved by the tax authority.</param>
/// <param name="TotalAmount">With VAT.</param>
/// <param name="TaxTotals">The VAT.</param>
/// <param name="PaymentMethod">C for cash, V for a card, O for others.</param>
/// <param name="Adjustment">Always 0. Reserved by the tax authority.</param>
internal record EtaReceipt(
  EtaReceiptHeader Header,
  EtaReceiptType DocumentType,
  EtaSeller Seller,
  EtaBuyer Buyer,
  IReadOnlyList<EtaReceiptLine> ItemData,
  decimal TotalSales,
  decimal TotalCommercialDiscount,
  decimal TotalItemsDiscount,
  decimal NetAmount,
  decimal FeesAmount,
  decimal TotalAmount,
  IReadOnlyList<EtaTaxTotal> TaxTotals,
  string PaymentMethod,
  decimal Adjustment);

/// <param name="DateTimeIssued">In UTC.</param>
/// <param name="ReceiptNumber">Our number.</param>
/// <param name="Uuid">The hash of the receipt while this is empty.</param>
/// <param name="PreviousUuid">The receipt before it at the point of sale. Empty for the first.</param>
/// <param name="ReferenceUuid">Only for a return: the receipt of the sale.</param>
/// <param name="ReferenceOldUuid">The receipt with mistakes that this one replaces, or empty.</param>
/// <param name="Currency">Of every amount on the receipt.</param>
/// <param name="ExchangeRate">To EGP. Only for other currencies.</param>
/// <param name="OrderNumber">Our number of the order.</param>
internal record EtaReceiptHeader(
  string DateTimeIssued,
  string ReceiptNumber,
  string Uuid,
  [property: JsonPropertyName("previousUUID")] string PreviousUuid,
  [property: JsonPropertyName("referenceUUID")] string? ReferenceUuid,
  [property: JsonPropertyName("referenceOldUUID")] string ReferenceOldUuid,
  string Currency,
  decimal? ExchangeRate,
  [property: JsonPropertyName("sOrderNameCode")] string OrderNumber);

/// <param name="ReceiptType">s for a sale, r for a return.</param>
/// <param name="TypeVersion">1.2.</param>
internal record EtaReceiptType(string ReceiptType, string TypeVersion);

internal record EtaSeller(
  string Rin,
  string CompanyTradeName,
  string BranchCode,
  EtaAddress BranchAddress,
  string DeviceSerialNumber,
  string ActivityCode);

/// <param name="Type">P for a person.</param>
/// <param name="Id">The national ID, which only large receipts need.</param>
/// <param name="Name">The person's name.</param>
internal record EtaBuyer(string Type, string? Id, string Name);

internal record EtaReceiptLine(
  string InternalCode,
  string Description,
  string ItemType,
  string ItemCode,
  string UnitType,
  decimal Quantity,
  decimal UnitPrice,
  decimal NetSale,
  decimal TotalSale,
  decimal Total,
  IReadOnlyList<EtaReceiptDiscount>? CommercialDiscountData,
  IReadOnlyList<EtaTax>? TaxableItems);

internal record EtaReceiptDiscount(decimal Amount, string Description);
