using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.UseCases.Invoices;

/// <param name="ElectronicStatus">
/// Of its e-invoice or its e-receipt. Missing when a receipt is due and wasn't sent, and null when nothing was sent.
/// </param>
public record InvoiceSummaryDto(
  int Id,
  string Number,
  int OrderId,
  string OrderNumber,
  int CustomerId,
  string CustomerName,
  string Status,
  DateTime IssuedAtUtc,
  string Currency,
  decimal Total,
  decimal PaidAmount,
  decimal Balance,
  decimal RefundDue,
  string? ElectronicStatus);

/// <param name="GetsReceipt">
/// True when the sale is to a person and the company issues e-receipts, so it can't get an e-invoice.
/// </param>
public record InvoiceDto(
  int Id,
  string Number,
  int OrderId,
  string OrderNumber,
  int CustomerId,
  string CustomerName,
  string Status,
  DateTime IssuedAtUtc,
  string Currency,
  decimal ExchangeRate,
  decimal DiscountPercent,
  decimal ShippingFee,
  decimal Vat,
  decimal Total,
  decimal PaidAmount,
  decimal CreditedAmount,
  decimal Balance,
  decimal RefundDue,
  IReadOnlyList<InvoiceLineDto> Lines,
  IReadOnlyList<PaymentDto> Payments,
  ElectronicDocumentDto? ElectronicInvoice,
  bool GetsReceipt,
  bool IsDelivered,
  ElectronicDocumentDto? ElectronicReceipt);

public record InvoiceLineDto(int BookId, string Title, decimal UnitPrice, int Quantity, decimal Total,
  string VatTreatment, decimal VatRate, decimal Vat);

/// <param name="Amount">Negative for a refund.</param>
/// <param name="Method">How it was paid.</param>
/// <param name="Reference">Such as a transfer or cheque number.</param>
/// <param name="PaidAtUtc">When it was recorded.</param>
public record PaymentDto(decimal Amount, string Method, string? Reference, DateTime PaidAtUtc);
