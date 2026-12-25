using Vogen;

namespace BookStore.Core.ElectronicInvoiceAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct ElectronicCreditNoteId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("ElectronicCreditNoteId must be positive.");
}
