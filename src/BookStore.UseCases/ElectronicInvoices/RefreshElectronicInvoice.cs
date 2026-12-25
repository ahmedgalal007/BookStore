using Ardalis.Specification;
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
    if (!document.Status.IsActive) return Result.Success();

    var refreshed = document.Status == ElectronicInvoiceStatus.Sending
      ? await FindLostAsync(document, ct)
      : await UpdateStatusAsync(document, ct);
    if (refreshed.IsSuccess) await documents.SaveChangesAsync(ct);
    return refreshed;
  }

  private async Task<Result> FindLostAsync(ElectronicInvoice document, CancellationToken ct)
  {
    var found = await taxAuthority.FindAsync(DocumentNumber.ForInvoice(document.InvoiceId.Value), document.SentAtUtc,
      ct);
    if (!found.IsSuccess) return Result.Invalid(found.ValidationErrors);

    var now = clock.GetUtcNow().UtcDateTime;
    if (found.Value is { } received) document.MarkReceived(received.Uuid, received.LongId);
    else if (now - document.SentAtUtc > ElectronicInvoice.ArrivalTime) document.MarkFailed("It never arrived.");
    else document.MarkChecked(now);
    return Result.Success();
  }

  private async Task<Result> UpdateStatusAsync(ElectronicInvoice document, CancellationToken ct)
  {
    var state = await taxAuthority.GetStateAsync(document.Uuid!, ct);
    if (!state.IsSuccess) return Result.Invalid(state.ValidationErrors);

    document.UpdateStatus(state.Value.Status, state.Value.Error, clock.GetUtcNow().UtcDateTime);
    return Result.Success();
  }
}

public static class ElectronicInvoiceLookup
{
  /// <summary>The invoice's document in the system, real or test, that we are connected to.</summary>
  public static async Task<ElectronicInvoice?> FindCurrentAsync(this IReadRepositoryBase<ElectronicInvoice> documents,
    InvoiceId invoiceId, ITaxAuthority taxAuthority, CancellationToken ct) =>
    (await documents.ListAsync(new ElectronicInvoicesByInvoiceSpec(invoiceId), ct))
      .SingleOrDefault(d => d.IsProduction == (taxAuthority.Connection == TaxAuthorityConnection.Production));
}
