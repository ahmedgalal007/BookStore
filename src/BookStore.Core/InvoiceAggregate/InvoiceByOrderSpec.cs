using BookStore.Core.OrderAggregate;

namespace BookStore.Core.InvoiceAggregate;

public class InvoiceByOrderSpec : SingleResultSpecification<Invoice>
{
  public InvoiceByOrderSpec(OrderId orderId) => Query.Where(invoice => invoice.OrderId == orderId);
}
