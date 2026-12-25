using Vogen;

namespace BookStore.Core.PublisherAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct BookSeriesId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("BookSeriesId must be positive.");
}
