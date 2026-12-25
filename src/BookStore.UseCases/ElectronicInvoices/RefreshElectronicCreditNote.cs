using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>Asks the tax authority what became of a return's credit note, and records it.</summary>
public record RefreshElectronicCreditNoteCommand(CustomerReturnId ReturnId) : ICommand<Result>;

public class RefreshElectronicCreditNoteHandler(
  IRepository<ElectronicCreditNote> documents,
  ITaxAuthority taxAuthority,
  TimeProvider clock) : ICommandHandler<RefreshElectronicCreditNoteCommand, Result>
{
  public async ValueTask<Result> Handle(RefreshElectronicCreditNoteCommand command, CancellationToken ct)
  {
    var document = await documents.FindCurrentAsync(command.ReturnId, taxAuthority, ct);
    if (document is null) return Result.NotFound();

    return await taxAuthority.RefreshAsync(documents, document, DocumentNumber.ForReturn(command.ReturnId.Value),
      clock.GetUtcNow().UtcDateTime, ct);
  }
}
