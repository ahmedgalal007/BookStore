using Vogen;

namespace BookStore.Core.PurchaseOrderAggregate;

// See ContributorId for why deserialization skips Validate.
[ValueObject<int>(deserializationStrictness: DeserializationStrictness.AllowAnything)]
public readonly partial struct PurchaseOrderId
{
  private static Validation Validate(int value)
      => value > 0 ? Validation.Ok : Validation.Invalid("PurchaseOrderId must be positive.");
}
