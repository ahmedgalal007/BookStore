using BookStore.Core;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Signs a credit note for the books that came back and sends it to the tax authority, which must already have
/// accepted their invoice.
/// </summary>
public record SendElectronicCreditNoteCommand(CustomerReturnId ReturnId) : ICommand<Result>;

public class SendElectronicCreditNoteHandler(
  IRepository<ElectronicCreditNote> documents,
  IReadRepository<ElectronicInvoice> invoiceDocuments,
  IReadRepository<CustomerReturn> returns,
  ITaxAuthority taxAuthority,
  TimeProvider clock) : ICommandHandler<SendElectronicCreditNoteCommand, Result>
{
  public async ValueTask<Result> Handle(SendElectronicCreditNoteCommand command, CancellationToken ct)
  {
    var customerReturn = await returns.GetByIdAsync(command.ReturnId, ct);
    if (customerReturn is null) return Result.NotFound();

    if (taxAuthority.Connection == TaxAuthorityConnection.NotConfigured)
    {
      return BusinessRule.Broken("einvoice.not_configured", "The tax authority's credentials are missing.");
    }

    if (customerReturn.Status != ReturnStatus.Received)
    {
      return BusinessRule.Broken("return.wrong_status", "Only a received return has a credit note.");
    }

    var invoice = await invoiceDocuments.FindCurrentAsync(customerReturn.InvoiceId, taxAuthority, ct);
    if (invoice?.Status != ElectronicInvoiceStatus.Valid)
    {
      return BusinessRule.Broken("einvoice.invoice_not_valid", "The tax authority must accept the invoice first.");
    }

    var content = taxAuthority.PrepareCreditNote(new ElectronicCreditNoteData(customerReturn,
      DocumentNumber.ForReturn(customerReturn.Id.Value), invoice.Uuid!, invoice.Content));
    if (!content.IsSuccess) return Result.Invalid(content.ValidationErrors);

    var now = clock.GetUtcNow().UtcDateTime;
    return await taxAuthority.SendAsync<ElectronicCreditNote, ElectronicCreditNoteId>(documents,
      await documents.FindCurrentAsync(customerReturn.Id, taxAuthority, ct),
      () => new ElectronicCreditNote(customerReturn, taxAuthority.IsProduction, content.Value, now), content.Value,
      now, ct);
  }
}
