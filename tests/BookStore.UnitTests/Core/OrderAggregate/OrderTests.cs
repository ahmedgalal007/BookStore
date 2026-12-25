using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UnitTests.Core.OrderAggregate;

public class OrderTests
{
  private static readonly BookId _firstId = BookId.From(1);
  private static readonly BookId _secondId = BookId.From(2);

  internal static Order CreateOrder(decimal discountPercent = 0, decimal shippingFee = 0, decimal unitPrice = 100)
  {
    var order = new Order(CustomerId.From(1), Currency.EGP, 1, discountPercent, shippingFee, "Cairo", null,
      DateTime.UtcNow) { Id = OrderId.From(1) };
    order.AddLine(CreateBook(_firstId), unitPrice, 3).IsSuccess.ShouldBeTrue();
    order.AddLine(CreateBook(_secondId), unitPrice, 1).IsSuccess.ShouldBeTrue();
    return order;
  }

  private static Book CreateBook(BookId id) => new("Book", PublisherId.From(1), 100, Currency.EGP) { Id = id };

  private static string CodeOf(Ardalis.Result.Result result) => result.ValidationErrors.Single().ErrorCode;

  [Fact]
  public void Total_AppliesTheDiscountToBooksAndNotToShipping() =>
    CreateOrder(discountPercent: 25, shippingFee: 50).Total.ShouldBe(350);

  [Fact]
  public void LineTotal_IsRoundedToTheCurrency()
  {
    var order = CreateOrder(discountPercent: 15, unitPrice: 33.33m);

    order.Lines.Select(l => l.Total).ShouldBe([84.99m, 28.33m]);
  }

  [Fact]
  public void AddLine_RejectsTheSameBookTwice() =>
    CodeOf(CreateOrder().AddLine(CreateBook(_firstId), 100, 1)).ShouldBe("order.duplicate_book");

  [Fact]
  public void AddLine_RejectsABookThatIsNoLongerSold()
  {
    var book = CreateBook(BookId.From(3));
    book.SetActive(false);

    CodeOf(CreateOrder().AddLine(book, 100, 1)).ShouldBe("order.book_not_sold");
  }

  [Fact]
  public void Confirm_WorksOnce()
  {
    var order = CreateOrder();

    order.Confirm().IsSuccess.ShouldBeTrue();
    CodeOf(order.Confirm()).ShouldBe("order.wrong_status");
  }

  [Fact]
  public void Status_FollowsPartialShipments()
  {
    var order = CreateOrder();
    order.Confirm();
    BookQuantity[] first = [new(_firstId, 2)];
    BookQuantity[] rest = [new(_firstId, 1), new(_secondId, 1)];

    order.Allocate(first).IsSuccess.ShouldBeTrue();
    order.Status.ShouldBe(OrderStatus.Confirmed);

    order.MarkShipped(first);
    order.Status.ShouldBe(OrderStatus.PartiallyShipped);

    order.MarkDelivered(first);
    order.Status.ShouldBe(OrderStatus.PartiallyShipped);

    order.Allocate(rest).IsSuccess.ShouldBeTrue();
    order.MarkShipped(rest);
    order.Status.ShouldBe(OrderStatus.Shipped);

    order.MarkDelivered(rest);
    order.Status.ShouldBe(OrderStatus.Delivered);
  }

  [Fact]
  public void Allocate_RejectsMoreCopiesThanOrdered()
  {
    var order = CreateOrder();
    order.Confirm();
    order.Allocate([new(_firstId, 2)]).IsSuccess.ShouldBeTrue();

    CodeOf(order.Allocate([new(_firstId, 2)])).ShouldBe("shipment.too_many_copies");
    CodeOf(order.Allocate([new(_secondId, 1), new(_secondId, 1)])).ShouldBe("shipment.too_many_copies");
  }

  [Fact]
  public void Allocate_NeedsAConfirmedOrder() =>
    CodeOf(CreateOrder().Allocate([new(_firstId, 1)])).ShouldBe("order.wrong_status");

  [Fact]
  public void Cancel_IsBlockedByAShipmentUntilItIsReleased()
  {
    var order = CreateOrder();
    order.Confirm();
    BookQuantity[] items = [new(_firstId, 1)];
    order.Allocate(items);

    CodeOf(order.Cancel()).ShouldBe("order.has_shipments");

    order.Release(items);
    order.Cancel().IsSuccess.ShouldBeTrue();
    order.Status.ShouldBe(OrderStatus.Cancelled);
  }
}
