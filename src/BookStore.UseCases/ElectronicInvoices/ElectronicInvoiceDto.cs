using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <param name="Status">Sending, Submitted, Valid, Invalid, CancellationRequested, Cancelled, Rejected or Failed.</param>
/// <param name="IsProduction">False when it was sent to the tax authority's test system.</param>
/// <param name="SentAtUtc">When it was last sent.</param>
/// <param name="Uuid">The tax authority's number for it.</param>
/// <param name="Error">What the tax authority said was wrong.</param>
/// <param name="CancelReason">The reason given for cancelling it.</param>
public record ElectronicInvoiceDto(string Status, bool IsProduction, DateTime SentAtUtc, string? Uuid, string? Error,
  string? CancelReason)
{
  public static ElectronicInvoiceDto From(ElectronicInvoice document) => new(document.Status.Name,
    document.IsProduction, document.SentAtUtc, document.Uuid, document.Error, document.CancelReason);
}
