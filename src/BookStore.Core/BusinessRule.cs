namespace BookStore.Core;

/// <summary>
/// Builds the result of a broken business rule. The code is stable, so clients can translate it;
/// the message is English text for developers and logs.
/// </summary>
public static class BusinessRule
{
  public static Result Broken(string code, string message) =>
    Result.Invalid(new ValidationError(string.Empty, message, code, ValidationSeverity.Error));
}
