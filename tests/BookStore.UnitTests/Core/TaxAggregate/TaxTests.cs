using BookStore.Core.CustomerAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UnitTests.Core.OrderAggregate;

namespace BookStore.UnitTests.Core.TaxAggregate;

public class TaxTests
{
  private static readonly PostalAddress _address = PostalAddress.From("القاهرة", "وسط البلد", "شارع", "6");
  private static readonly PostalAddress _noAddress = PostalAddress.From(null, null, null, null);

  [Fact]
  public void NothingIsTaxedUntilTheCompanyChargesVat()
  {
    var rules = new TaxProfile().RulesFor(new Customer("Shop", CustomerType.Bookstore));

    rules.For(isVatable: true).ShouldBe((VatTreatment.NotCharged, 0m));
  }

  [Fact]
  public void Vat_IsAddedToTheShippingWhenTheCompanySaysSo()
  {
    var order = OrderTests.CreateOrder(discountPercent: 25, shippingFee: 50);

    order.ApplyVat(new VatRules(true, 14, IsShippingVatable: true, IsExport: false), []);

    order.Vat.ShouldBe(7);
    order.Total.ShouldBe(357);
    order.Lines.ShouldAllBe(line => line.VatTreatment == VatTreatment.Exempt);
  }

  [Fact]
  public void Vat_CannotChangeAfterTheOrderIsConfirmed()
  {
    var order = OrderTests.CreateOrder();
    order.Confirm();

    order.ApplyVat(VatRules.NoVat, []).ValidationErrors.Single().ErrorCode.ShouldBe("order.wrong_status");
  }

  [Theory]
  [InlineData("EG-123456789-BOOK", true)]
  [InlineData("EG-123456789-BOOK-1", true)]
  [InlineData("9789770000007", true)]
  [InlineData("EG-123-BOOK", false)]
  [InlineData("EG-123456789-", false)]
  [InlineData("978-977-0000-00-7", false)]
  public void ItemCode_IsTheCompanysOwnOrABarcode(string code, bool isValid) => ItemCode.IsValid(code).ShouldBe(isValid);

  [Theory]
  [InlineData("Business", "12345678", null, "tax.wrong_registration_number")]
  [InlineData("Business", null, null, "tax.wrong_registration_number")]
  [InlineData("Business", "123456789", "SA", "tax.wrong_country")]
  [InlineData("Person", "123", null, "tax.wrong_national_id")]
  [InlineData("Foreigner", "SA1", null, "tax.wrong_country")]
  public void TaxDetails_RejectMistakes(string type, string? taxId, string? country, string code) =>
    CustomerTaxDetails.Create(TaxpayerType.FromName(type), taxId, country, _address)
      .ValidationErrors.Single().ErrorCode.ShouldBe(code);

  [Fact]
  public void TaxDetails_NeedAnAddressExceptForAPerson()
  {
    CustomerTaxDetails.Create(TaxpayerType.Business, "123456789", null, _noAddress)
      .ValidationErrors.Single().ErrorCode.ShouldBe("tax.address_incomplete");
    CustomerTaxDetails.Create(TaxpayerType.Person, "29001011234567", null, _noAddress).IsSuccess.ShouldBeTrue();
  }
}
