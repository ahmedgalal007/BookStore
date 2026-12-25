using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

public class ElectronicInvoicesByInvoiceSpec : Specification<ElectronicInvoice>
{
  public ElectronicInvoicesByInvoiceSpec(InvoiceId invoiceId) =>
    Query.Where(document => document.InvoiceId == invoiceId);
}
