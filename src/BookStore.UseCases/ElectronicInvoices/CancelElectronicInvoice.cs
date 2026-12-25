using BookStore.Core;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Asks the tax authority to cancel an e-invoice. It allows this only for some days; after that the way back
/// is a credit note. The invoice itself stays as it is.
/// </summary>
public record CancelElectronicInvoiceCommand(InvoiceId InvoiceId, string Reason) : ICommand<Result>;

public class CancelElectronicInvoiceHandler(
  IRepository<ElectronicInvoice> documents,
  IReadRepository<ElectronicCreditNote> creditNotes,
  ITaxAuthority taxAuthority) : ICommandHandler<CancelElectronicInvoiceCommand, Result>
{
  public async ValueTask<Result> Handle(CancelElectronicInvoiceCommand command, CancellationToken ct)
  {
    var document = await documents.FindCurrentAsync(command.InvoiceId, taxAuthority, ct);
    if (document is null) return Result.NotFound();

    var ofInvoice = await creditNotes.ListAsync(new ElectronicCreditNotesByInvoiceSpec(command.InvoiceId), ct);
    if (ofInvoice.Any(note => note.IsProduction == taxAuthority.IsProduction && note.Status.IsActive))
    {
      return BusinessRule.Broken("einvoice.has_credit_note", "Cancel the credit notes of the invoice first.");
    }

    return await taxAuthority.CancelAsync(documents, document, command.Reason, ct);
  }
}
