namespace BookStore.Core.CurrencyAggregate;

/// <summary>
/// The currencies the store trades in. The value is the ISO 4217 number and the name is its code.
/// </summary>
public sealed class Currency : SmartEnum<Currency>
{
  public static readonly Currency EGP = new(nameof(EGP), 818);
  public static readonly Currency SAR = new(nameof(SAR), 682);
  public static readonly Currency AED = new(nameof(AED), 784);
  public static readonly Currency QAR = new(nameof(QAR), 634);
  public static readonly Currency KWD = new(nameof(KWD), 414, 3);
  public static readonly Currency BHD = new(nameof(BHD), 48, 3);
  public static readonly Currency OMR = new(nameof(OMR), 512, 3);
  public static readonly Currency JOD = new(nameof(JOD), 400, 3);
  public static readonly Currency LYD = new(nameof(LYD), 434, 3);
  public static readonly Currency TND = new(nameof(TND), 788, 3);
  public static readonly Currency DZD = new(nameof(DZD), 12);
  public static readonly Currency MAD = new(nameof(MAD), 504);
  public static readonly Currency SDG = new(nameof(SDG), 938);
  public static readonly Currency USD = new(nameof(USD), 840);
  public static readonly Currency EUR = new(nameof(EUR), 978);
  public static readonly Currency GBP = new(nameof(GBP), 826);

  /// <summary>Exchange rates and sales reports are expressed in this currency.</summary>
  // A property, because SmartEnum would count another field as a second EGP.
  public static Currency Base => EGP;

  public int DecimalPlaces { get; }

  private Currency(string name, int value, int decimalPlaces = 2) : base(name, value) =>
    DecimalPlaces = decimalPlaces;

  public decimal Round(decimal amount) =>
    Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);

  /// <summary>True when the amount has no more decimals than the currency allows.</summary>
  public bool IsExact(decimal amount) => Round(amount) == amount;
}
