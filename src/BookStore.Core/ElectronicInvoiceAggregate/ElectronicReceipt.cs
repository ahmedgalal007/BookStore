using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

/// <summary>
/// A receipt at the tax authority, for a sale to a person or for books that a person gave back. The receipts of a
/// point of sale form a chain, in which each names the one before it.
/// </summary>
public class ElectronicReceipt : ElectronicDocument<ElectronicReceipt, ElectronicReceiptId>
{
  /// <summary>In EGP. The tax authority wants a person's national ID on receipts from this total on.</summary>
  public const decimal NationalIdThreshold = 150_000;

  public const int NumberMaxLength = 50;
  public const int DeviceMaxLength = 100;
  public const int UrlMaxLength = 500;

  /// <summary>Our number of the invoice or the return, such as INV-000012 or RET-000012.</summary>
  public string Number { get; private set; } = null!;
  public InvoiceId InvoiceId { get; private set; }

  /// <summary>Null for the sale itself.</summary>
  public CustomerReturnId? ReturnId { get; private set; }

  /// <summary>The point of sale that issued it, and its place there.</summary>
  public string DeviceSerialNumber { get; private set; } = null!;
  public int Sequence { get; private set; }

  /// <summary>Empty for the first receipt of a point of sale.</summary>
  public string PreviousReceiptUuid { get; private set; } = null!;

  /// <summary>
  /// The number that we work out from the content. <see cref="ElectronicDocument{TDocument,TId}.Uuid"/> is the
  /// same, but only once the tax authority has the receipt.
  /// </summary>
  public string ReceiptUuid { get; private set; } = null!;

  /// <summary>The receipt on the tax authority's website, for the customer.</summary>
  public string PublicUrl { get; private set; } = null!;

  private ElectronicReceipt() { }

  public ElectronicReceipt(string number, InvoiceId invoiceId, CustomerReturnId? returnId, bool isProduction,
    ReceiptPosition position, PreparedReceipt receipt, DateTime nowUtc)
    : base(isProduction, receipt.Content, nowUtc)
  {
    Number = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(number), NumberMaxLength);
    InvoiceId = invoiceId;
    ReturnId = returnId;
    Take(position, receipt);
  }

  /// <summary>Replaces a receipt that the tax authority didn't accept.</summary>
  public Result SendAgain(ReceiptPosition position, PreparedReceipt receipt, DateTime nowUtc)
  {
    var again = SendAgain(receipt.Content, nowUtc);
    if (again.IsSuccess) Take(position, receipt);
    return again;
  }

  private void Take(ReceiptPosition position, PreparedReceipt receipt)
  {
    DeviceSerialNumber = Guard.Against.StringTooLong(
      Guard.Against.NullOrWhiteSpace(position.DeviceSerialNumber), DeviceMaxLength);
    Sequence = Guard.Against.NegativeOrZero(position.Sequence);
    PreviousReceiptUuid = position.PreviousReceiptUuid;
    ReceiptUuid = Guard.Against.NullOrWhiteSpace(receipt.Uuid);
    PublicUrl = receipt.PublicUrl;
  }
}

/// <summary>A place in the chain of a point of sale.</summary>
/// <param name="DeviceSerialNumber">The point of sale.</param>
/// <param name="Sequence">1 for its first receipt.</param>
/// <param name="PreviousReceiptUuid">Empty for its first receipt.</param>
public record ReceiptPosition(string DeviceSerialNumber, int Sequence, string PreviousReceiptUuid)
{
  /// <param name="deviceSerialNumber">The point of sale.</param>
  /// <param name="last">Its last receipt, or null when it has none yet.</param>
  public static ReceiptPosition After(string deviceSerialNumber, ElectronicReceipt? last) =>
    new(deviceSerialNumber, (last?.Sequence ?? 0) + 1, last?.ReceiptUuid ?? "");

  /// <summary>The place that a receipt has already.</summary>
  public static ReceiptPosition Of(ElectronicReceipt receipt) =>
    new(receipt.DeviceSerialNumber, receipt.Sequence, receipt.PreviousReceiptUuid);
}

/// <param name="Content">The receipt as it is sent.</param>
/// <param name="Uuid">Its number, which is a hash of the content.</param>
/// <param name="PublicUrl">Where the customer can see it once it is accepted.</param>
public record PreparedReceipt(string Content, string Uuid, string PublicUrl);
