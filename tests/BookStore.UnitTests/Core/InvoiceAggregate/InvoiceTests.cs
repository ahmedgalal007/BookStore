using BookStore.Core.InvoiceAggregate;
using BookStore.UnitTests.Core.OrderAggregate;

namespace BookStore.UnitTests.Core.InvoiceAggregate;

public class InvoiceTests
{
  private static Invoice CreateInvoice(decimal discountPercent = 0)
  {
    var order = OrderTests.CreateOrder(discountPercent);
    order.Confirm();
    return new Invoice(order, DateTime.UtcNow);
  }

  private static Ardalis.Result.Result Pay(Invoice invoice, decimal amount) =>
    invoice.RecordPayment(amount, PaymentMethod.Cash, null, DateTime.UtcNow);

  private static Ardalis.Result.Result Refund(Invoice invoice, decimal amount) =>
    invoice.Refund(amount, PaymentMethod.Cash, null, DateTime.UtcNow);

  [Fact]
  public void NeedsAConfirmedOrder() =>
    Should.Throw<ArgumentException>(() => new Invoice(OrderTests.CreateOrder(), DateTime.UtcNow));

  [Fact]
  public void Status_FollowsPaymentsAndRefunds()
  {
    var invoice = CreateInvoice();
    invoice.Status.ShouldBe(InvoiceStatus.Unpaid);

    Pay(invoice, 100).IsSuccess.ShouldBeTrue();
    invoice.Status.ShouldBe(InvoiceStatus.PartiallyPaid);

    Pay(invoice, 300).IsSuccess.ShouldBeTrue();
    invoice.Status.ShouldBe(InvoiceStatus.Paid);
    invoice.Balance.ShouldBe(0);

    Refund(invoice, 400).IsSuccess.ShouldBeTrue();
    invoice.Status.ShouldBe(InvoiceStatus.Unpaid);
    invoice.Payments.Sum(p => p.Amount).ShouldBe(0);
  }

  [Theory]
  [InlineData(401, "invoice.overpaid")]
  [InlineData(1.005, "invoice.too_many_decimals")]
  public void RecordPayment_RejectsWrongAmounts(decimal amount, string code) =>
    Pay(CreateInvoice(), amount).ValidationErrors.Single().ErrorCode.ShouldBe(code);

  [Fact]
  public void Refund_CannotExceedWhatWasPaid()
  {
    var invoice = CreateInvoice();
    Pay(invoice, 50);

    Refund(invoice, 51).ValidationErrors.Single().ErrorCode.ShouldBe("invoice.refund_too_large");
  }

  [Fact]
  public void Void_NeedsPaymentsToBeRefunded()
  {
    var invoice = CreateInvoice();
    Pay(invoice, 50);
    invoice.Void().ValidationErrors.Single().ErrorCode.ShouldBe("invoice.has_payments");

    Refund(invoice, 50);
    invoice.Void().IsSuccess.ShouldBeTrue();
    invoice.Balance.ShouldBe(0);
    Pay(invoice, 1).ValidationErrors.Single().ErrorCode.ShouldBe("invoice.void");
  }

  [Fact]
  public void AFreeOrderIsPaidFromTheStart() =>
    CreateInvoice(discountPercent: 100).Status.ShouldBe(InvoiceStatus.Paid);
}
