namespace BookStore.Core.ElectronicInvoiceAggregate;

public sealed class ElectronicInvoiceStatus : SmartEnum<ElectronicInvoiceStatus>
{
  /// <summary>On its way. It stays so when the answer is lost, until we ask whether it arrived.</summary>
  public static readonly ElectronicInvoiceStatus Sending = new(nameof(Sending), 1);

  /// <summary>Received by the tax authority, which is still checking it.</summary>
  public static readonly ElectronicInvoiceStatus Submitted = new(nameof(Submitted), 2);
  public static readonly ElectronicInvoiceStatus Valid = new(nameof(Valid), 3);

  /// <summary>Received, but the tax authority found mistakes in it.</summary>
  public static readonly ElectronicInvoiceStatus Invalid = new(nameof(Invalid), 4);
  public static readonly ElectronicInvoiceStatus CancellationRequested = new(nameof(CancellationRequested), 5);
  public static readonly ElectronicInvoiceStatus Cancelled = new(nameof(Cancelled), 6);

  /// <summary>The buyer refused it on the tax authority's portal.</summary>
  public static readonly ElectronicInvoiceStatus Rejected = new(nameof(Rejected), 7);

  /// <summary>Never received.</summary>
  public static readonly ElectronicInvoiceStatus Failed = new(nameof(Failed), 8);

  private ElectronicInvoiceStatus(string name, int value) : base(name, value) { }

  /// <summary>True while the document counts, or may count, at the tax authority.</summary>
  public bool IsActive => this == Sending || this == Submitted || this == Valid || this == CancellationRequested;
}
