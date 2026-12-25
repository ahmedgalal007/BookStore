using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>The Egyptian Tax Authority's e-invoicing system.</summary>
public interface ITaxAuthority
{
  TaxAuthorityConnection Connection { get; }

  bool IsProduction => Connection == TaxAuthorityConnection.Production;

  /// <summary>Writes the invoice in the tax authority's format and signs it. Sends nothing.</summary>
  Result<string> Prepare(ElectronicInvoiceData data);

  /// <summary>Like <see cref="Prepare"/>, for the books that came back from an invoice.</summary>
  Result<string> PrepareCreditNote(ElectronicCreditNoteData data);

  Task<SendOutcome> SendAsync(string content, CancellationToken ct);

  /// <summary>Looks for a document whose sending was never answered.</summary>
  /// <returns>Null when the tax authority doesn't have it.</returns>
  Task<Result<ReceivedDocument?>> FindAsync(string number, DateTime sentAtUtc, CancellationToken ct);

  Task<Result<DocumentState>> GetStateAsync(string uuid, CancellationToken ct);

  Task<Result> CancelAsync(string uuid, string reason, CancellationToken ct);
}

public enum TaxAuthorityConnection
{
  /// <summary>The credentials are missing.</summary>
  NotConfigured,

  /// <summary>The tax authority's test system. Nothing sent there has legal effect.</summary>
  Test,
  Production
}

/// <param name="Invoice">The invoice to send.</param>
/// <param name="Number">Its number, such as INV-000012.</param>
/// <param name="Customer">The buyer.</param>
/// <param name="Profile">The seller.</param>
/// <param name="ItemCodes">The code of every book on the invoice, by book id.</param>
public record ElectronicInvoiceData(Invoice Invoice, string Number, Customer Customer, TaxProfile Profile,
  IReadOnlyDictionary<int, string> ItemCodes);

/// <param name="Return">The received return.</param>
/// <param name="Number">Its number, such as RET-000012.</param>
/// <param name="InvoiceUuid">The tax authority's number for the invoice.</param>
/// <param name="InvoiceContent">The invoice as it was sent. The credit note must agree with it.</param>
public record ElectronicCreditNoteData(CustomerReturn Return, string Number, string InvoiceUuid, string InvoiceContent);

/// <summary>What became of a document that was sent.</summary>
public abstract record SendOutcome
{
  public sealed record Received(ReceivedDocument Document) : SendOutcome;

  /// <summary>It was certainly not taken in, so it can be sent again.</summary>
  public sealed record Refused(string Error) : SendOutcome;

  /// <summary>No clear answer. Sending it again could register the sale twice.</summary>
  public sealed record Unknown : SendOutcome;
}

public record ReceivedDocument(string Uuid, string? LongId, string? SubmissionId);

/// <param name="Status">Submitted, Valid, Invalid, Rejected, Cancelled or CancellationRequested.</param>
/// <param name="Error">What was wrong, when it is invalid.</param>
public record DocumentState(ElectronicInvoiceStatus Status, string? Error);
