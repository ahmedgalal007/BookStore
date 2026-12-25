using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>The Egyptian Tax Authority's e-receipt system, where this system signs in as a point of sale.</summary>
public interface IReceiptAuthority
{
  TaxAuthorityConnection Connection { get; }

  bool IsProduction => Connection == TaxAuthorityConnection.Production;

  /// <summary>The point of sale that we sign in as.</summary>
  string DeviceSerialNumber { get; }

  /// <summary>Writes the receipt of a sale in the tax authority's format. Sends nothing.</summary>
  PreparedReceipt Prepare(SaleReceiptData data, ReceiptHeader header);

  /// <summary>Like <see cref="Prepare"/>, for the books that came back from a sale.</summary>
  PreparedReceipt PrepareReturn(ReturnReceiptData data, ReceiptHeader header);

  /// <summary>Makes sure that the tax authority can be reached before anything is recorded as sent.</summary>
  Task<Result> SignInAsync(CancellationToken ct);

  Task<SendOutcome> SendAsync(string content, CancellationToken ct);

  /// <summary>Looks for a receipt whose sending was never answered.</summary>
  /// <returns>Null when the tax authority doesn't have it, or found mistakes in it.</returns>
  Task<Result<ReceivedDocument?>> FindAsync(string uuid, CancellationToken ct);

  Task<Result<DocumentState>> GetStateAsync(string submissionId, string uuid, CancellationToken ct);
}

/// <param name="Number">Our number, such as INV-000012 or RET-000012.</param>
/// <param name="IssuedAtUtc">The current time.</param>
/// <param name="Position">The receipt's place in the chain of its point of sale.</param>
/// <param name="ReplacedUuid">The receipt that this one corrects, or null.</param>
public record ReceiptHeader(string Number, DateTime IssuedAtUtc, ReceiptPosition Position, string? ReplacedUuid);

/// <param name="Invoice">The sale.</param>
/// <param name="OrderNumber">Such as ORD-000012.</param>
/// <param name="Customer">The person who bought.</param>
/// <param name="Profile">The seller.</param>
/// <param name="ItemCodes">The code of every book on the invoice, by book id.</param>
public record SaleReceiptData(Invoice Invoice, string OrderNumber, Customer Customer, TaxProfile Profile,
  IReadOnlyDictionary<int, string> ItemCodes);

/// <param name="Return">The received return.</param>
/// <param name="SaleUuid">The tax authority's number for the sale's receipt.</param>
/// <param name="SaleContent">That receipt as it was sent. The return must agree with it.</param>
public record ReturnReceiptData(CustomerReturn Return, string SaleUuid, string SaleContent);
