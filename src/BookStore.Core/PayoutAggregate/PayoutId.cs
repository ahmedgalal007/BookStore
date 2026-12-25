using Vogen;

namespace BookStore.Core.PayoutAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct PayoutId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("PayoutId must be positive.");
}
