using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.UseCases.Returns;

/// <param name="Credit">What the customer gets back with VAT, in the invoice's currency. Zero until the books are received.</param>
/// <param name="CreditVat">The part of it that is VAT.</param>
/// <param name="NeedsCreditNote">
/// The tax authority has the invoice, but no credit note for the books that came back.
/// </param>
/// <param name="CreditNote">The credit note at the tax authority, if it was ever sent.</param>
/// <param name="NeedsReceipt">The tax authority has the sale's receipt, but none for the books that came back.</param>
/// <param name="Receipt">The e-receipt of the return at the tax authority, if it was ever sent.</param>
public record ReturnDto(
  int Id,
  string Number,
  int OrderId,
  string OrderNumber,
  int InvoiceId,
  string CustomerName,
  string Status,
  string Reason,
  string? Notes,
  DateTime CreatedAtUtc,
  DateTime? ReceivedAtUtc,
  string Currency,
  decimal Credit,
  decimal CreditVat,
  bool NeedsCreditNote,
  ElectronicDocumentDto? CreditNote,
  bool NeedsReceipt,
  ElectronicDocumentDto? Receipt,
  IReadOnlyList<ReturnLineDto> Lines);

/// <param name="BookId">The book.</param>
/// <param name="Title">Its title on the order.</param>
/// <param name="Quantity">Copies that the customer asked to return.</param>
/// <param name="RestockedQuantity">Copies that came back and can be sold again.</param>
/// <param name="DamagedQuantity">Copies that came back and can't be sold again.</param>
/// <param name="Credit">What the customer gets back for them, before VAT.</param>
/// <param name="CreditVat">The VAT on top of it.</param>
public record ReturnLineDto(int BookId, string Title, int Quantity, int RestockedQuantity, int DamagedQuantity,
  decimal Credit, decimal CreditVat);
