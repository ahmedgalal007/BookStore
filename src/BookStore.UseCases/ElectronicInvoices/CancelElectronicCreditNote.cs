using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Asks the tax authority to cancel a return's credit note, which it allows only for some days. The return itself
/// stays as it is.
/// </summary>
public record CancelElectronicCreditNoteCommand(CustomerReturnId ReturnId, string Reason) : ICommand<Result>;

public class CancelElectronicCreditNoteHandler(IRepository<ElectronicCreditNote> documents, ITaxAuthority taxAuthority)
  : ICommandHandler<CancelElectronicCreditNoteCommand, Result>
{
  public async ValueTask<Result> Handle(CancelElectronicCreditNoteCommand command, CancellationToken ct)
  {
    var document = await documents.FindCurrentAsync(command.ReturnId, taxAuthority, ct);
    if (document is null) return Result.NotFound();

    return await taxAuthority.CancelAsync(documents, document, command.Reason, ct);
  }
}
