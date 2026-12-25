using Vogen;

namespace BookStore.Core.InvoiceAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct InvoiceId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("InvoiceId must be positive.");
}
