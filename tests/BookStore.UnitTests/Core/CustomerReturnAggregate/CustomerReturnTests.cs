using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UnitTests.Core.OrderAggregate;

namespace BookStore.UnitTests.Core.CustomerReturnAggregate;

public class CustomerReturnTests
{
  private static readonly BookId _firstId = BookId.From(1);
  private static readonly BookId _secondId = BookId.From(2);

  /// <summary>A delivered order for three copies of the first book and one of the second, with its invoice.</summary>
  private static (Order Order, Invoice Invoice) Deliver(decimal unitPrice = 100, decimal shippingFee = 0)
  {
    var order = OrderTests.CreateOrder(unitPrice: unitPrice, shippingFee: shippingFee);
    order.Confirm();
    var invoice = new Invoice(order, DateTime.UtcNow) { Id = InvoiceId.From(1) };
    BookQuantity[] all = [new(_firstId, 3), new(_secondId, 1)];
    order.Allocate(all);
    order.MarkShipped(all);
    order.MarkDelivered(all);
    return (order, invoice);
  }

  private static CustomerReturn Open(Order order, Invoice invoice, params BookQuantity[] items)
  {
    order.PutInReturn(items).IsSuccess.ShouldBeTrue();
    return new CustomerReturn(invoice, items, ReturnReason.Unsold, null, DateTime.UtcNow);
  }

  private static string CodeOf(Ardalis.Result.Result result) => result.ValidationErrors.Single().ErrorCode;

  [Fact]
  public void OnlyDeliveredCopiesCanBeReturned()
  {
    var order = OrderTests.CreateOrder();
    order.Confirm();
    CodeOf(order.PutInReturn([new(_firstId, 1)])).ShouldBe("return.not_delivered");

    (order, _) = Deliver();
    order.PutInReturn([new(_firstId, 2)]).IsSuccess.ShouldBeTrue();
    CodeOf(order.PutInReturn([new(_firstId, 2)])).ShouldBe("return.not_delivered");
    CodeOf(order.PutInReturn([new(_secondId, 1), new(_secondId, 1)])).ShouldBe("return.not_delivered");
    CodeOf(order.PutInReturn([])).ShouldBe("return.empty");
    order.Status.ShouldBe(OrderStatus.Delivered);
  }

  [Fact]
  public void Receive_CreditsGoodAndDamagedCopiesButNotMissingOnes()
  {
    var (order, invoice) = Deliver(shippingFee: 50);
    var customerReturn = Open(order, invoice, new(_firstId, 3), new(_secondId, 1));

    customerReturn.Receive([new(_firstId, 1, 1)], invoice, DateTime.UtcNow).IsSuccess.ShouldBeTrue();
    order.TakeOutOfReturn(customerReturn.GetItemsNotReceived());

    customerReturn.Credit.ShouldBe(200);
    invoice.Total.ShouldBe(450);
    invoice.CreditedAmount.ShouldBe(200);
    invoice.Balance.ShouldBe(250);
    order.Lines.Select(l => l.QuantityToReturn).ShouldBe([1, 1]);
    CodeOf(customerReturn.Receive([new(_firstId, 1, 0)], invoice, DateTime.UtcNow)).ShouldBe("return.wrong_status");
    CodeOf(customerReturn.Cancel()).ShouldBe("return.wrong_status");
  }

  [Fact]
  public void ReturningALineInPartsCreditsExactlyItsTotal()
  {
    // 3 copies at 33.335, so the line is 100.01 and a copy is not a round amount.
    var (order, invoice) = Deliver(unitPrice: 33.335m);
    var credits = Enumerable.Range(0, 3).Select(_ =>
    {
      var customerReturn = Open(order, invoice, new BookQuantity(_firstId, 1));
      customerReturn.Receive([new(_firstId, 1, 0)], invoice, DateTime.UtcNow).IsSuccess.ShouldBeTrue();
      return customerReturn.Credit;
    }).ToList();

    credits.Sum().ShouldBe(invoice.Lines[0].Total);
    credits.ShouldAllBe(credit => credit == decimal.Round(credit, 2));
  }

  [Fact]
  public void AReturnAfterPaymentIsDueAsARefund()
  {
    var (order, invoice) = Deliver();
    invoice.RecordPayment(400, PaymentMethod.Cash, null, DateTime.UtcNow);
    var customerReturn = Open(order, invoice, new BookQuantity(_secondId, 1));
    customerReturn.Receive([new(_secondId, 0, 1)], invoice, DateTime.UtcNow);

    invoice.RefundDue.ShouldBe(100);
    invoice.Balance.ShouldBe(0);

    invoice.Refund(100, PaymentMethod.Cash, null, DateTime.UtcNow).IsSuccess.ShouldBeTrue();
    invoice.RefundDue.ShouldBe(0);
    invoice.Status.ShouldBe(InvoiceStatus.Paid);
  }

  [Fact]
  public void Receive_RejectsWrongCopiesAndChangesNothing()
  {
    var (order, invoice) = Deliver();
    var customerReturn = Open(order, invoice, new BookQuantity(_firstId, 2));

    foreach (var received in new ReceivedCopies[][]
      { [new(_firstId, 2, 1)], [new(_secondId, 1, 0)], [new(_firstId, 1, 0), new(_firstId, 1, 0)] })
    {
      CodeOf(customerReturn.Receive(received, invoice, DateTime.UtcNow)).ShouldBe("return.too_many_copies");
    }

    CodeOf(customerReturn.Receive([new(_firstId, 0, 0)], invoice, DateTime.UtcNow)).ShouldBe("return.nothing_received");
    invoice.CreditedAmount.ShouldBe(0);
    customerReturn.Status.ShouldBe(ReturnStatus.Requested);
  }

  [Fact]
  public void Cancel_LetsTheCustomerReturnTheCopiesLater()
  {
    var (order, invoice) = Deliver();
    var customerReturn = Open(order, invoice, new BookQuantity(_firstId, 3));

    customerReturn.Cancel().IsSuccess.ShouldBeTrue();
    order.TakeOutOfReturn(customerReturn.GetItemsNotReceived());

    order.PutInReturn([new(_firstId, 3)]).IsSuccess.ShouldBeTrue();
  }
}
