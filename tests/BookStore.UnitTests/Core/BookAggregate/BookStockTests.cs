using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UnitTests.Core.BookAggregate;

public class BookStockTests
{
  private static readonly DateTime _now = new(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc);
  private readonly Book _book = new("Book", PublisherId.From(1), 100, Currency.EGP);

  [Fact]
  public void EveryChangeIsRecordedWithItsBalance()
  {
    _book.MoveStock(10, StockReason.Opening, _now).IsSuccess.ShouldBeTrue();
    _book.MoveStock(-3, StockReason.Damaged, _now, note: " wet ").IsSuccess.ShouldBeTrue();
    _book.MoveStock(0, StockReason.Correction, _now).IsSuccess.ShouldBeTrue();

    _book.StockQuantity.ShouldBe(7);
    _book.NewMovements.Select(m => (m.Place, m.Reason, m.Change, m.Balance, m.Note)).ShouldBe([
      (StockPlace.Warehouse, StockReason.Opening, 10, 10, null),
      (StockPlace.Warehouse, StockReason.Damaged, -3, 7, "wet")]);
  }

  [Fact]
  public void MoreCopiesThanThereAreCannotLeave()
  {
    _book.MoveStock(2, StockReason.Opening, _now);
    _book.ReportPublisherStock(5, _now, null);

    var result = _book.ReturnToPublisher(3, _now, null);

    result.ValidationErrors.Single().ErrorCode.ShouldBe("book.insufficient_stock");
    (_book.StockQuantity, _book.PublisherStock).ShouldBe((2, 5));
    _book.NewMovements.Count.ShouldBe(2);
  }

  [Fact]
  public void ACountKeepsTheCopiesOfConfirmedOrdersAside()
  {
    _book.MoveStock(10, StockReason.Opening, _now);

    _book.CountStock(counted: 12, reserved: 4, _now, null).IsSuccess.ShouldBeTrue();
    _book.StockQuantity.ShouldBe(8);

    _book.CountStock(counted: 3, reserved: 4, _now, null).ValidationErrors.Single().ErrorCode
      .ShouldBe("stock.fewer_than_reserved");
    _book.StockQuantity.ShouldBe(8);
  }

  [Fact]
  public void ThePublishersStockIsUnknownUntilItTells()
  {
    _book.ReceiveFromPublisher(5, _now, null);
    _book.PublisherStock.ShouldBeNull();

    _book.ReportPublisherStock(4, _now, null);
    _book.ReceiveFromPublisher(6, _now.AddDays(1), null); // More than it said it had.
    _book.PublisherStock.ShouldBe(0);
    _book.ReturnToPublisher(2, _now.AddDays(1), null);

    (_book.StockQuantity, _book.PublisherStock).ShouldBe((9, 2));
    _book.PublisherStockReportedAtUtc.ShouldBe(_now);
    _book.NewMovements.Where(m => m.Place == StockPlace.Publisher).Select(m => (m.Change, m.Balance))
      .ShouldBe([(4, 4), (-4, 0), (2, 2)]);
  }
}
