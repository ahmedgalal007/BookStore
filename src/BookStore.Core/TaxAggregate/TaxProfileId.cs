using Vogen;

namespace BookStore.Core.TaxAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct TaxProfileId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("TaxProfileId must be positive.");
}
