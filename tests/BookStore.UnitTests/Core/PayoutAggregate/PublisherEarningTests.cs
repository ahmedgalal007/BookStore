using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UnitTests.Core.PayoutAggregate;

public class PublisherEarningTests
{
  private static readonly DateOnly _soldOn = new(2026, 12, 25);

  private static PublisherEarning Sell(Publisher publisher, decimal unitPrice, int quantity, decimal discountPercent = 0,
    decimal exchangeRate = 1)
  {
    var order = new Order(CustomerId.From(1), Currency.EGP, exchangeRate, discountPercent, 50, "Cairo", null,
      DateTime.UtcNow) { Id = OrderId.From(1) };
    order.AddLine(new Book("Book", publisher.Id, unitPrice, Currency.EGP) { Id = BookId.From(1) }, unitPrice, quantity);
    order.Confirm();
    var invoice = new Invoice(order, DateTime.UtcNow);
    return new PublisherEarning(publisher, invoice, invoice.Lines.Single(), _soldOn);
  }

  private static Publisher CreatePublisher() => new("Publisher") { Id = PublisherId.From(1) };

  [Fact]
  public void ANewPublisherGets60PercentOfTheDiscountedPriceAfter30Days()
  {
    var earning = Sell(CreatePublisher(), unitPrice: 100, quantity: 2, discountPercent: 25);

    earning.Amount.ShouldBe(90);
    earning.Copies.ShouldBe(2);
    earning.DueOn.ShouldBe(new DateOnly(2027, 1, 24));
  }

  [Fact]
  public void AShareOfTheCoverPriceIgnoresTheDiscount()
  {
    var publisher = CreatePublisher();
    publisher.SetPayoutTerms(50, ShareBasis.CoverPrice, 0);

    var earning = Sell(publisher, unitPrice: 100, quantity: 2, discountPercent: 25);

    earning.Amount.ShouldBe(100);
    earning.DueOn.ShouldBe(_soldOn);
  }

  [Fact]
  public void AmountIsConvertedToEgpAndRounded() =>
    Sell(CreatePublisher(), unitPrice: 3.33m, quantity: 1, exchangeRate: 48.123456m).Amount.ShouldBe(96.15m);

  [Fact]
  public void ReturningEveryCopyInPartsGivesBackTheWholeAmount()
  {
    var publisher = CreatePublisher();
    publisher.SetPayoutTerms(100, ShareBasis.SalePrice, 10);
    var sale = Sell(publisher, unitPrice: 33.335m, quantity: 3);

    var returns = new[] { 1, 1, 1 }.Select(copies => sale.Return(copies, DateTime.UtcNow)).ToList();

    returns.Sum(r => r.Amount).ShouldBe(-sale.Amount);
    returns.ShouldAllBe(r => r.Copies == -1 && r.Amount < 0 && r.DueOn == sale.DueOn);
    sale.ReturnedCopies.ShouldBe(3);
    Should.Throw<ArgumentException>(() => sale.Return(1, DateTime.UtcNow));
  }
}
