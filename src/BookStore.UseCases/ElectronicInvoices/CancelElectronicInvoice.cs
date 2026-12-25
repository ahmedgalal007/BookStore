using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Asks the tax authority to cancel an e-invoice. It allows this only for some days; after that the way back
/// is a credit note. The invoice itself stays as it is.
/// </summary>
public record CancelElectronicInvoiceCommand(InvoiceId InvoiceId, string Reason) : ICommand<Result>;

public class CancelElectronicInvoiceHandler(IRepository<ElectronicInvoice> documents, ITaxAuthority taxAuthority)
  : ICommandHandler<CancelElectronicInvoiceCommand, Result>
{
  public async ValueTask<Result> Handle(CancelElectronicInvoiceCommand command, CancellationToken ct)
  {
    var document = await documents.FindCurrentAsync(command.InvoiceId, taxAuthority, ct);
    if (document is null) return Result.NotFound();

    var allowed = document.CanBeCancelled();
    if (!allowed.IsSuccess) return allowed;

    var cancelled = await taxAuthority.CancelAsync(document.Uuid!, command.Reason, ct);
    if (!cancelled.IsSuccess) return cancelled;

    document.MarkCancellationRequested(command.Reason);
    await documents.SaveChangesAsync(CancellationToken.None);
    return Result.Success();
  }
}
