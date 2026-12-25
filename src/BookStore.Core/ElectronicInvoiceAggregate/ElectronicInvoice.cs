using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

public class ElectronicInvoice : ElectronicDocument<ElectronicInvoice, ElectronicInvoiceId>
{
  public InvoiceId InvoiceId { get; private set; }

  private ElectronicInvoice() { }

  public ElectronicInvoice(InvoiceId invoiceId, bool isProduction, string content, DateTime nowUtc)
    : base(isProduction, content, nowUtc) => InvoiceId = invoiceId;
}
