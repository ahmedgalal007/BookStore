using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

public class ElectronicCreditNotesByReturnSpec : Specification<ElectronicCreditNote>
{
  public ElectronicCreditNotesByReturnSpec(CustomerReturnId returnId) =>
    Query.Where(document => document.ReturnId == returnId);
}

public class ElectronicCreditNotesByInvoiceSpec : Specification<ElectronicCreditNote>
{
  public ElectronicCreditNotesByInvoiceSpec(InvoiceId invoiceId) =>
    Query.Where(document => document.InvoiceId == invoiceId);
}
