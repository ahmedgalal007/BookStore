namespace BookStore.Core.InvoiceAggregate;

public sealed class InvoiceStatus : SmartEnum<InvoiceStatus>
{
  public static readonly InvoiceStatus Unpaid = new(nameof(Unpaid), 1);
  public static readonly InvoiceStatus PartiallyPaid = new(nameof(PartiallyPaid), 2);

  /// <summary>Nothing is owed any more: it was paid, or its books were returned.</summary>
  public static readonly InvoiceStatus Paid = new(nameof(Paid), 3);

  /// <summary>The order was cancelled, so nothing is owed.</summary>
  public static readonly InvoiceStatus Void = new(nameof(Void), 4);

  private InvoiceStatus(string name, int value) : base(name, value) { }
}
