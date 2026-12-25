using Vogen;

namespace BookStore.Core.CustomerAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct CustomerId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("CustomerId must be positive.");
}
