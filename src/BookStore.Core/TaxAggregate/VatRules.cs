namespace BookStore.Core.TaxAggregate;

/// <summary>How to tax the sales to one customer. See <see cref="TaxProfile.RulesFor"/>.</summary>
public record VatRules(bool ChargesVat, decimal StandardRate, bool IsShippingVatable, bool IsExport)
{
  /// <summary>For a company that isn't registered for VAT.</summary>
  public static readonly VatRules NoVat = new(false, 0, false, false);

  public (VatTreatment Treatment, decimal Rate) For(bool isVatable) =>
    !ChargesVat ? (VatTreatment.NotCharged, 0)
      : IsExport ? (VatTreatment.Export, 0)
      : isVatable ? (VatTreatment.Standard, StandardRate)
      : (VatTreatment.Exempt, 0);
}
