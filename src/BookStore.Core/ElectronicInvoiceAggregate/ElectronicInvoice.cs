using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

/// <summary>
/// An invoice at the tax authority's e-invoicing system. An invoice has at most one in the real system and
/// one in the test system. Sending it again after a failure reuses the same record.
/// </summary>
public class ElectronicInvoice : EntityBase<ElectronicInvoice, ElectronicInvoiceId>, IAggregateRoot
{
  public const int ReferenceMaxLength = 100;
  public const int ErrorMaxLength = 2000;
  public const int ReasonMaxLength = 200;

  /// <summary>How long to wait before a document that can't be found counts as never received.</summary>
  public static readonly TimeSpan ArrivalTime = TimeSpan.FromMinutes(10);

  public InvoiceId InvoiceId { get; private set; }

  /// <summary>False for the tax authority's test system, where nothing has legal effect.</summary>
  public bool IsProduction { get; private set; }
  public ElectronicInvoiceStatus Status { get; private set; } = ElectronicInvoiceStatus.Sending;

  /// <summary>The signed document, exactly as it was sent.</summary>
  public string Content { get; private set; } = null!;
  public DateTime SentAtUtc { get; private set; }
  public DateTime? CheckedAtUtc { get; private set; }

  /// <summary>The tax authority's own number for the document.</summary>
  public string? Uuid { get; private set; }
  public string? LongId { get; private set; }

  /// <summary>What the tax authority said was wrong.</summary>
  public string? Error { get; private set; }
  public string? CancelReason { get; private set; }

  /// <summary>See <see cref="OrderAggregate.Order.Version"/>.</summary>
  public int Version { get; private set; }

  private ElectronicInvoice() { }

  public ElectronicInvoice(InvoiceId invoiceId, bool isProduction, string content, DateTime nowUtc)
  {
    InvoiceId = invoiceId;
    IsProduction = isProduction;
    StartSending(content, nowUtc);
  }

  public Result SendAgain(string content, DateTime nowUtc)
  {
    if (Status.IsActive)
    {
      return BusinessRule.Broken("einvoice.already_sent", "The invoice was already sent to the tax authority.");
    }

    StartSending(content, nowUtc);
    return Result.Success();
  }

  public void MarkReceived(string uuid, string? longId)
  {
    Uuid = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(uuid), ReferenceMaxLength);
    LongId = longId;
    ChangeTo(ElectronicInvoiceStatus.Submitted);
  }

  public void MarkFailed(string error) => ChangeTo(ElectronicInvoiceStatus.Failed, error);

  /// <summary>Takes over what the tax authority says now.</summary>
  public void UpdateStatus(ElectronicInvoiceStatus status, string? error, DateTime nowUtc)
  {
    ChangeTo(status, error);
    CheckedAtUtc = nowUtc;
  }

  /// <summary>Keeps the status, but remembers that we asked.</summary>
  public void MarkChecked(DateTime nowUtc)
  {
    CheckedAtUtc = nowUtc;
    Version++;
  }

  public Result CanBeCancelled() =>
    Status == ElectronicInvoiceStatus.Valid
      ? Result.Success()
      : BusinessRule.Broken("einvoice.wrong_status", $"An e-invoice that is {Status.Name} can't be cancelled.");

  public void MarkCancellationRequested(string reason)
  {
    CancelReason = Guard.Against.StringTooLong(Guard.Against.NullOrWhiteSpace(reason).Trim(), ReasonMaxLength);
    ChangeTo(ElectronicInvoiceStatus.CancellationRequested);
  }

  private void StartSending(string content, DateTime nowUtc)
  {
    Content = Guard.Against.NullOrWhiteSpace(content);
    SentAtUtc = nowUtc;
    CheckedAtUtc = null;
    Uuid = LongId = CancelReason = null;
    ChangeTo(ElectronicInvoiceStatus.Sending);
  }

  private void ChangeTo(ElectronicInvoiceStatus status, string? error = null)
  {
    Status = status;
    Error = error is { Length: > ErrorMaxLength } ? error[..ErrorMaxLength] : error;
    Version++;
  }
}
