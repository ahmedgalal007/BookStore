using Vogen;

namespace BookStore.Core.CategoryAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct CategoryId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("CategoryId must be positive.");
}
