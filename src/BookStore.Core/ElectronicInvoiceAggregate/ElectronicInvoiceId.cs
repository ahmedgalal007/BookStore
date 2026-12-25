using Vogen;

namespace BookStore.Core.ElectronicInvoiceAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct ElectronicInvoiceId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("ElectronicInvoiceId must be positive.");
}
