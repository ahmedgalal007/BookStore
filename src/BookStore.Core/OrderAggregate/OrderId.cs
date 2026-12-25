using Vogen;

namespace BookStore.Core.OrderAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct OrderId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("OrderId must be positive.");
}
