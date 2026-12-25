namespace BookStore.Core.TaxAggregate;

/// <summary>Why a sale has VAT or not. The tax authority asks for the reason, not only the amount.</summary>
public sealed class VatTreatment : SmartEnum<VatTreatment>
{
  /// <summary>The company didn't charge VAT at all when it sold this. Zero, so that sales from before VAT read as this.</summary>
  public static readonly VatTreatment NotCharged = new(nameof(NotCharged), 0);

  /// <summary>The law exempts it, as it does books, newspapers and magazines (Law 67 of 2016, exempt list, item 26).</summary>
  public static readonly VatTreatment Exempt = new(nameof(Exempt), 1);
  public static readonly VatTreatment Standard = new(nameof(Standard), 2);

  /// <summary>Sold abroad, at 0%.</summary>
  public static readonly VatTreatment Export = new(nameof(Export), 3);

  private VatTreatment(string name, int value) : base(name, value) { }
}
