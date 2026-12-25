using Ardalis.Specification;
using BookStore.Core;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>What the receipts of sales and of returns have in common on their way to the tax authority.</summary>
internal static class ReceiptFlow
{
  // Two receipts must not take the same place in the chain. Between servers, a unique index sees to that.
  private static readonly SemaphoreSlim _chain = new(1, 1);

  public static Task<ElectronicReceipt?> FindCurrentAsync(this IReadRepositoryBase<ElectronicReceipt> receipts,
    string number, IReceiptAuthority authority, CancellationToken ct) =>
    receipts.SingleOrDefaultAsync(new ElectronicReceiptByNumberSpec(number, authority.IsProduction), ct);

  /// <param name="authority">Where to send it.</param>
  /// <param name="receipts">Where the receipt is kept.</param>
  /// <param name="number">Our number for it.</param>
  /// <param name="invoiceId">The sale.</param>
  /// <param name="returnId">The return, or null for the sale itself.</param>
  /// <param name="prepare">Writes it, once its place in the chain is known.</param>
  /// <param name="clock">Tells the time of issue.</param>
  /// <param name="ct">Stops it only before the receipt is on its way.</param>
  public static async Task<Result> SendAsync(this IReceiptAuthority authority, IRepository<ElectronicReceipt> receipts,
    string number, InvoiceId invoiceId, CustomerReturnId? returnId, Func<ReceiptHeader, PreparedReceipt> prepare,
    TimeProvider clock, CancellationToken ct)
  {
    var signedIn = await authority.SignInAsync(ct);
    if (!signedIn.IsSuccess) return signedIn;

    ElectronicReceipt? receipt;
    await _chain.WaitAsync(ct);
    try
    {
      receipt = await receipts.FindCurrentAsync(number, authority, ct);
      if (receipt?.Status.IsActive == true)
      {
        return BusinessRule.Broken("einvoice.already_sent", "It was already sent to the tax authority.");
      }

      // A corrected receipt keeps its place, so that the receipts after it stay as they are.
      var device = authority.DeviceSerialNumber;
      var position = receipt?.DeviceSerialNumber == device
        ? ReceiptPosition.Of(receipt)
        : ReceiptPosition.After(device,
          await receipts.SingleOrDefaultAsync(new LastElectronicReceiptSpec(device, authority.IsProduction), ct));

      var now = clock.GetUtcNow().UtcDateTime;
      var prepared = prepare(new ReceiptHeader(number, now, position, receipt?.ReceiptUuid));

      // Saved before it is sent, as in ElectronicDocumentFlow.
      if (receipt is null)
      {
        receipt = await receipts.AddAsync(new ElectronicReceipt(number, invoiceId, returnId, authority.IsProduction,
          position, prepared, now), ct);
      }
      else
      {
        var again = receipt.SendAgain(position, prepared, now);
        if (!again.IsSuccess) return again;
        await receipts.SaveChangesAsync(ct);
      }
    }
    finally
    {
      _chain.Release();
    }

    return await receipts.RecordAsync(receipt, await authority.SendAsync(receipt.Content, CancellationToken.None));
  }
}
