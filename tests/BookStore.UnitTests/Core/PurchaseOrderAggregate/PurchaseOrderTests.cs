using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;

namespace BookStore.UnitTests.Core.PurchaseOrderAggregate;

public class PurchaseOrderTests
{
  private static readonly DateTime _now = new(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc);
  private static readonly BookId _firstId = BookId.From(1);
  private static readonly BookId _secondId = BookId.From(2);
  private static readonly BookId _thirdId = BookId.From(3);

  private readonly PurchaseOrder _order =
    new(PublisherId.From(1), [new(_firstId, 10), new(_secondId, 5)], " by truck ", _now);

  private static string CodeOf(Ardalis.Result.Result result) => result.ValidationErrors.Single().ErrorCode;

  [Theory]
  [InlineData(null, 0, 0, 0)] // Nobody watches it.
  [InlineData(10, 11, 0, 0)] // Not low.
  [InlineData(10, 10, 0, 10)]
  [InlineData(10, 3, 0, 17)]
  [InlineData(10, 3, 7, 10)]
  [InlineData(10, 3, 8, 0)] // Enough is on its way.
  [InlineData(0, 0, 0, 1)]
  [InlineData(int.MaxValue, 0, 0, int.MaxValue)]
  public void ALowBookIsOrderedUpToTwiceItsLevel(int? level, int available, int onOrder, int expected) =>
    PurchaseOrder.SuggestQuantity(level, available, onOrder).ShouldBe(expected);

  [Fact]
  public void OnlyADraftCanBeChanged()
  {
    _order.Notes.ShouldBe("by truck");
    _order.Change([new(_secondId, 7), new(_thirdId, 1)], null).IsSuccess.ShouldBeTrue();
    _order.Lines.Select(line => (line.BookId, line.Quantity)).ShouldBe([(_secondId, 7), (_thirdId, 1)]);
    _order.Notes.ShouldBeNull();
    CodeOf(_order.Receive([new(_secondId, 1)])).ShouldBe("purchase_order.wrong_status");

    _order.MarkSent(new DateOnly(2027, 1, 5), _now).IsSuccess.ShouldBeTrue();

    (_order.Status, _order.SentAtUtc, _order.ExpectedOn)
      .ShouldBe((PurchaseOrderStatus.Sent, _now, new DateOnly(2027, 1, 5)));
    CodeOf(_order.Change([new(_firstId, 1)], null)).ShouldBe("purchase_order.wrong_status");
    CodeOf(_order.MarkSent(null, _now)).ShouldBe("purchase_order.wrong_status");
  }

  [Fact]
  public void ItIsReceivedWhenEveryCopyArrived()
  {
    _order.MarkSent(null, _now);

    _order.Receive([new(_firstId, 4)]).IsSuccess.ShouldBeTrue();
    _order.Status.ShouldBe(PurchaseOrderStatus.PartiallyReceived);
    _order.Receive([new(_firstId, 6), new(_secondId, 5)]).IsSuccess.ShouldBeTrue();

    _order.Status.ShouldBe(PurchaseOrderStatus.Received);
    CodeOf(_order.Cancel()).ShouldBe("purchase_order.wrong_status");
  }

  [Fact]
  public void AWrongDeliveryChangesNothing()
  {
    _order.MarkSent(null, _now);

    foreach (var items in new BookQuantity[][]
      { [new(_secondId, 1), new(_firstId, 11)], [new(_thirdId, 1)], [new(_firstId, 1), new(_firstId, 1)] })
    {
      CodeOf(_order.Receive(items)).ShouldBe("purchase_order.too_many_copies");
    }

    _order.Status.ShouldBe(PurchaseOrderStatus.Sent);
    _order.Lines.ShouldAllBe(line => line.ReceivedQuantity == 0);
  }

  [Fact]
  public void CancellingKeepsWhatArrived()
  {
    _order.Cancel().IsSuccess.ShouldBeTrue();
    _order.Status.ShouldBe(PurchaseOrderStatus.Cancelled);

    var partial = new PurchaseOrder(PublisherId.From(1), [new(_firstId, 10)], null, _now);
    partial.MarkSent(null, _now);
    partial.Receive([new(_firstId, 4)]);
    partial.Cancel().IsSuccess.ShouldBeTrue();

    partial.Status.ShouldBe(PurchaseOrderStatus.Closed);
    partial.Lines.Single().ReceivedQuantity.ShouldBe(4);
    CodeOf(partial.Receive([new(_firstId, 1)])).ShouldBe("purchase_order.wrong_status");
  }
}
