using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

/// <summary>Tells the tax authority that a received return lowered an invoice that it already has.</summary>
public class ElectronicCreditNote : ElectronicDocument<ElectronicCreditNote, ElectronicCreditNoteId>
{
  public CustomerReturnId ReturnId { get; private set; }

  /// <summary>The invoice that the books were sold on.</summary>
  public InvoiceId InvoiceId { get; private set; }

  private ElectronicCreditNote() { }

  public ElectronicCreditNote(CustomerReturn customerReturn, bool isProduction, string content, DateTime nowUtc)
    : base(isProduction, content, nowUtc)
  {
    ReturnId = customerReturn.Id;
    InvoiceId = customerReturn.InvoiceId;
  }
}
