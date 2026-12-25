using BookStore.Core.CustomerAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.UseCases.Tax;

public record TaxProfileDto(
  bool ChargesVat,
  decimal StandardRate,
  bool IsShippingVatable,
  string CompanyName,
  string RegistrationNumber,
  string BranchId,
  string ActivityCode,
  string Governorate,
  string City,
  string Street,
  string BuildingNumber,
  string BookItemCode,
  string ShippingItemCode,
  decimal NationalIdThreshold,
  string ElectronicInvoicing,
  bool IssuesReceipts,
  string ElectronicReceipts)
{
  public static TaxProfileDto From(TaxProfile profile, TaxAuthorityConnection invoices, TaxAuthorityConnection receipts) => new(
    profile.ChargesVat, profile.StandardRate, profile.IsShippingVatable, profile.CompanyName,
    profile.RegistrationNumber, profile.BranchId, profile.ActivityCode, profile.Address.Governorate,
    profile.Address.City, profile.Address.Street, profile.Address.BuildingNumber, profile.BookItemCode,
    profile.ShippingItemCode, profile.NationalIdThreshold, invoices.ToString(),
    profile.IssuesReceipts, receipts.ToString());
}

public record CustomerTaxDetailsDto(
  string Type,
  string? TaxId,
  string Country,
  string Governorate,
  string City,
  string Street,
  string BuildingNumber)
{
  public static CustomerTaxDetailsDto? From(CustomerTaxDetails? details) => details is null ? null : new(
    details.Type.Name, details.TaxId, details.Country, details.Address.Governorate, details.Address.City,
    details.Address.Street, details.Address.BuildingNumber);
}

/// <summary>What the monthly VAT return needs about the sales. All amounts are in EGP, at each invoice's own exchange rate.</summary>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
/// <param name="Currency">The currency of every amount in the report.</param>
/// <param name="InvoiceCount">Invoices issued in the period, without void ones.</param>
/// <param name="Sales">Books and shipping before VAT.</param>
/// <param name="Vat">The VAT charged on them.</param>
/// <param name="Rows">The same by treatment, such as exempt sales and exports.</param>
public record VatReportDto(
  DateOnly From,
  DateOnly To,
  string Currency,
  int InvoiceCount,
  decimal Sales,
  decimal Vat,
  IReadOnlyList<VatReportRowDto> Rows);

public record VatReportRowDto(string Treatment, decimal Rate, decimal Sales, decimal Vat);
