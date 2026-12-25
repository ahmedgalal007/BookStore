namespace BookStore.Core.TaxAggregate;

internal static class TaxErrors
{
  public static Result WrongRegistrationNumber() => BusinessRule.Broken("tax.wrong_registration_number",
    "A tax registration number has 9 digits.");

  public static Result WrongItemCode() => BusinessRule.Broken("tax.wrong_item_code",
    "An item code is EG-(registration number)-(code) or a GS1 barcode number.");
}
