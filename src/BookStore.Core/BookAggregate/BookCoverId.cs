using Vogen;

namespace BookStore.Core.BookAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<Guid>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct BookCoverId
{
  private static Validation Validate(Guid value)
      => value != Guid.Empty ? Validation.Ok : Validation.Invalid("BookCoverId must not be empty.");
}
