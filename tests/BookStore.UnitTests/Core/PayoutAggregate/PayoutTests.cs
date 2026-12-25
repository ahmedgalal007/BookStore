using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UnitTests.Core.PayoutAggregate;

public class PayoutTests
{
  private readonly Publisher _publisher = new("Publisher") { Id = PublisherId.From(1) };

  private Ardalis.Result.Result<Payout> Record(decimal amount, decimal balance) => Payout.Record(_publisher, balance,
    amount, PaymentMethod.Cash, " ", new DateOnly(2026, 12, 25), DateTime.UtcNow);

  [Fact]
  public void Record_ChangesThePublisherSoThatTwoPayoutsCannotBeSavedTogether()
  {
    Record(100, 100).Value.Reference.ShouldBeNull();
    _publisher.PayoutVersion.ShouldBe(1);
  }

  [Theory]
  [InlineData(101, 100, "payout.more_than_owed")]
  [InlineData(1, -5, "payout.more_than_owed")]
  [InlineData(1.005, 100, "payout.too_many_decimals")]
  public void Record_RejectsWrongAmounts(decimal amount, decimal balance, string code) =>
    Record(amount, balance).ValidationErrors.Single().ErrorCode.ShouldBe(code);

  [Fact]
  public void Cancel_WorksOnce()
  {
    var payout = Record(100, 100).Value;

    payout.Cancel(DateTime.UtcNow).IsSuccess.ShouldBeTrue();
    payout.Cancel(DateTime.UtcNow).ValidationErrors.Single().ErrorCode.ShouldBe("payout.already_cancelled");
  }
}
