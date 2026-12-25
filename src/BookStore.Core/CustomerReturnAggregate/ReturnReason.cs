namespace BookStore.Core.CustomerReturnAggregate;

public sealed class ReturnReason : SmartEnum<ReturnReason>
{
  /// <summary>A bookstore gives back copies it couldn't sell.</summary>
  public static readonly ReturnReason Unsold = new(nameof(Unsold), 1);
  public static readonly ReturnReason Damaged = new(nameof(Damaged), 2);
  public static readonly ReturnReason WrongBook = new(nameof(WrongBook), 3);
  public static readonly ReturnReason ChangedMind = new(nameof(ChangedMind), 4);
  public static readonly ReturnReason Other = new(nameof(Other), 5);

  private ReturnReason(string name, int value) : base(name, value) { }
}
