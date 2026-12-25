using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>Where an invoice, a credit note or a receipt stands at the tax authority.</summary>
/// <param name="Status">Sending, Submitted, Valid, Invalid, CancellationRequested, Cancelled, Rejected or Failed.</param>
/// <param name="IsProduction">False when it was sent to the tax authority's test system.</param>
/// <param name="SentAtUtc">When it was last sent.</param>
/// <param name="Uuid">The tax authority's number for it.</param>
/// <param name="Error">What the tax authority said was wrong.</param>
/// <param name="CancelReason">The reason given for cancelling it.</param>
/// <param name="PublicUrl">
/// The receipt on the tax authority's website, which also goes in its QR code. Only for receipts that were accepted.
/// </param>
public record ElectronicDocumentDto(string Status, bool IsProduction, DateTime SentAtUtc, string? Uuid, string? Error,
  string? CancelReason, string? PublicUrl = null)
{
  public static ElectronicDocumentDto From<TDocument, TId>(ElectronicDocument<TDocument, TId> document)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId> =>
    new(document.Status.Name, document.IsProduction, document.SentAtUtc, document.Uuid, document.Error,
      document.CancelReason);

  public static ElectronicDocumentDto From(ElectronicReceipt receipt) =>
    From<ElectronicReceipt, ElectronicReceiptId>(receipt) with
    {
      PublicUrl = receipt.Status == ElectronicInvoiceStatus.Valid ? receipt.PublicUrl : null
    };
}
