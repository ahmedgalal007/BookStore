using Vogen;

namespace BookStore.Core.PublisherAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct PublisherId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("PublisherId must be positive.");
}
