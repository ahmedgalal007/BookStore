using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>Asks the tax authority what became of a receipt, and records it.</summary>
/// <param name="Number">Our number of the invoice or the return. See <see cref="DocumentNumber"/>.</param>
public record RefreshReceiptCommand(string Number) : ICommand<Result>;

public class RefreshReceiptHandler(
  IRepository<ElectronicReceipt> receipts,
  IReceiptAuthority authority,
  TimeProvider clock) : ICommandHandler<RefreshReceiptCommand, Result>
{
  public async ValueTask<Result> Handle(RefreshReceiptCommand command, CancellationToken ct)
  {
    var receipt = await receipts.FindCurrentAsync(command.Number, authority, ct);
    if (receipt is null) return Result.NotFound();

    return await receipts.RefreshAsync(receipt, () => authority.FindAsync(receipt.ReceiptUuid, ct),
      () => authority.GetStateAsync(receipt.SubmissionId!, receipt.ReceiptUuid, ct), clock.GetUtcNow().UtcDateTime, ct);
  }
}
