namespace BookStore.UseCases.Staff;

/// <summary>
/// A password or session token on its way through the use cases. The LoggingBehavior logs commands with
/// their values, so this type shows nothing unless <see cref="Reveal"/> is called.
/// </summary>
public sealed class Secret(string value)
{
  public string Reveal() => value;

  public override string ToString() => "***";
}
