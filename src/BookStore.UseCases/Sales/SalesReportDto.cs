namespace BookStore.UseCases.Sales;

/// <summary>Sales between two days. All amounts are in EGP, at each order's own exchange rate.</summary>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
/// <param name="Currency">The currency of every amount in the report.</param>
/// <param name="InvoiceCount">Invoices issued in the period, without void ones.</param>
/// <param name="CopiesSold">Copies on those invoices.</param>
/// <param name="Invoiced">The total of those invoices, with shipping fees and VAT.</param>
/// <param name="Collected">Payments received in the period minus refunds, for invoices of any date.</param>
/// <param name="Outstanding">What customers owe now on all invoices, whatever the period.</param>
/// <param name="CopiesReturned">Copies that came back in the period, for invoices of any date.</param>
/// <param name="Returned">What was credited for those copies, with VAT.</param>
/// <param name="RefundsDue">What must be paid back to customers now on all invoices, whatever the period.</param>
/// <param name="ByPublisher">Book sales minus the period's returns, without shipping fees and VAT, best first.</param>
/// <param name="TopBooks">The ten books that sold the most, by amount, minus the period's returns.</param>
public record SalesReportDto(
  DateOnly From,
  DateOnly To,
  string Currency,
  int InvoiceCount,
  int CopiesSold,
  decimal Invoiced,
  decimal Collected,
  decimal Outstanding,
  int CopiesReturned,
  decimal Returned,
  decimal RefundsDue,
  IReadOnlyList<SalesRowDto> ByPublisher,
  IReadOnlyList<SalesRowDto> TopBooks);

public record SalesRowDto(int Id, string Name, int Copies, decimal Amount);
