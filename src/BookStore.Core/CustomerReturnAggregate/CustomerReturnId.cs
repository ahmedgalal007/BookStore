using Vogen;

namespace BookStore.Core.CustomerReturnAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct CustomerReturnId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("CustomerReturnId must be positive.");
}
