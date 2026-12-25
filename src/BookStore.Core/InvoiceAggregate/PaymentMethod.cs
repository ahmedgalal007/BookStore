namespace BookStore.Core.InvoiceAggregate;

public sealed class PaymentMethod : SmartEnum<PaymentMethod>
{
  public static readonly PaymentMethod Cash = new(nameof(Cash), 1);
  public static readonly PaymentMethod BankTransfer = new(nameof(BankTransfer), 2);
  public static readonly PaymentMethod Card = new(nameof(Card), 3);
  public static readonly PaymentMethod Cheque = new(nameof(Cheque), 4);
  public static readonly PaymentMethod MobileWallet = new(nameof(MobileWallet), 5);

  private PaymentMethod(string name, int value) : base(name, value) { }
}
