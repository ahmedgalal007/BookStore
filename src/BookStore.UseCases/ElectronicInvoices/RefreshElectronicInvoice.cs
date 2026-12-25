using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>Asks the tax authority what became of an e-invoice, and records it.</summary>
public record RefreshElectronicInvoiceCommand(InvoiceId InvoiceId) : ICommand<Result>;

public class RefreshElectronicInvoiceHandler(
  IRepository<ElectronicInvoice> documents,
  ITaxAuthority taxAuthority,
  TimeProvider clock) : ICommandHandler<RefreshElectronicInvoiceCommand, Result>
{
  public async ValueTask<Result> Handle(RefreshElectronicInvoiceCommand command, CancellationToken ct)
  {
    var document = await documents.FindCurrentAsync(command.InvoiceId, taxAuthority, ct);
    if (document is null) return Result.NotFound();

    return await taxAuthority.RefreshAsync(documents, document, DocumentNumber.ForInvoice(command.InvoiceId.Value),
      clock.GetUtcNow().UtcDateTime, ct);
  }
}
