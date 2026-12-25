using Ardalis.Specification;
using BookStore.Core;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>What invoices, credit notes and receipts have in common on their way to the tax authority.</summary>
internal static class ElectronicDocumentFlow
{
  /// <summary>The invoice's document in the system, real or test, that we are connected to.</summary>
  public static async Task<ElectronicInvoice?> FindCurrentAsync(this IReadRepositoryBase<ElectronicInvoice> documents,
    InvoiceId invoiceId, ITaxAuthority taxAuthority, CancellationToken ct) =>
    (await documents.ListAsync(new ElectronicInvoicesByInvoiceSpec(invoiceId), ct))
      .SingleOrDefault(d => d.IsProduction == taxAuthority.IsProduction);

  /// <summary>The return's document in the system, real or test, that we are connected to.</summary>
  public static async Task<ElectronicCreditNote?> FindCurrentAsync(
    this IReadRepositoryBase<ElectronicCreditNote> documents, CustomerReturnId returnId, ITaxAuthority taxAuthority,
    CancellationToken ct) =>
    (await documents.ListAsync(new ElectronicCreditNotesByReturnSpec(returnId), ct))
      .SingleOrDefault(d => d.IsProduction == taxAuthority.IsProduction);

  /// <param name="taxAuthority">Where to send it.</param>
  /// <param name="documents">Where the document is kept.</param>
  /// <param name="document">The one from an earlier attempt, if there was one.</param>
  /// <param name="create">Makes the first one.</param>
  /// <param name="content">The signed content.</param>
  /// <param name="nowUtc">The current time.</param>
  /// <param name="ct">Stops it only before the document is on its way.</param>
  public static async Task<Result> SendAsync<TDocument, TId>(this ITaxAuthority taxAuthority,
    IRepository<TDocument> documents, TDocument? document, Func<TDocument> create, string content, DateTime nowUtc,
    CancellationToken ct)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    // Saved before it is sent, so that a lost answer or a crash can't make us forget that it may have arrived.
    if (document is null)
    {
      document = await documents.AddAsync(create(), ct);
    }
    else
    {
      var again = document.SendAgain(content, nowUtc);
      if (!again.IsSuccess) return again;
      await documents.SaveChangesAsync(ct);
    }

    // From here on the document may be on its way, so a closed browser must not stop us from noting the answer.
    return await documents.RecordAsync(document, await taxAuthority.SendAsync(content, CancellationToken.None));
  }

  /// <summary>Records what became of a document that was sent.</summary>
  public static async Task<Result> RecordAsync<TDocument, TId>(this IRepository<TDocument> documents,
    ElectronicDocument<TDocument, TId> document, SendOutcome outcome)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    switch (outcome)
    {
      case SendOutcome.Received received:
        document.MarkReceived(received.Document.Uuid, received.Document.LongId, received.Document.SubmissionId);
        await documents.SaveChangesAsync(CancellationToken.None);
        return Result.Success();

      case SendOutcome.Refused refused:
        document.MarkFailed(refused.Error);
        await documents.SaveChangesAsync(CancellationToken.None);
        return BusinessRule.Broken("einvoice.refused", refused.Error);

      default:
        return BusinessRule.Broken("einvoice.no_answer",
          "The tax authority didn't answer. Check the status before sending it again.");
    }
  }

  /// <summary>Asks what became of the document, and records it.</summary>
  /// <param name="taxAuthority">Whom to ask.</param>
  /// <param name="documents">Where the document is kept.</param>
  /// <param name="document">The document.</param>
  /// <param name="number">Our number on it, to find it when its sending was never answered.</param>
  /// <param name="nowUtc">The current time.</param>
  /// <param name="ct">Stops it.</param>
  public static Task<Result> RefreshAsync<TDocument, TId>(this ITaxAuthority taxAuthority,
    IRepository<TDocument> documents, ElectronicDocument<TDocument, TId> document, string number, DateTime nowUtc,
    CancellationToken ct)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId> =>
    documents.RefreshAsync(document, () => taxAuthority.FindAsync(number, document.SentAtUtc, ct),
      () => taxAuthority.GetStateAsync(document.Uuid!, ct), nowUtc, ct);

  /// <param name="documents">Where the document is kept.</param>
  /// <param name="document">The document.</param>
  /// <param name="find">Looks for it when its sending was never answered.</param>
  /// <param name="getState">Asks about it once it has arrived.</param>
  /// <param name="nowUtc">The current time.</param>
  /// <param name="ct">Stops it.</param>
  public static async Task<Result> RefreshAsync<TDocument, TId>(this IRepository<TDocument> documents,
    ElectronicDocument<TDocument, TId> document, Func<Task<Result<ReceivedDocument?>>> find,
    Func<Task<Result<DocumentState>>> getState, DateTime nowUtc, CancellationToken ct)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    if (!document.Status.IsActive) return Result.Success();

    if (document.Status == ElectronicInvoiceStatus.Sending)
    {
      var found = await find();
      if (!found.IsSuccess) return Result.Invalid(found.ValidationErrors);

      if (found.Value is { } received) document.MarkReceived(received.Uuid, received.LongId, received.SubmissionId);
      else if (nowUtc - document.SentAtUtc > ElectronicDocument.ArrivalTime) document.MarkFailed("It never arrived.");
      else document.MarkChecked(nowUtc);
    }
    else
    {
      var state = await getState();
      if (!state.IsSuccess) return Result.Invalid(state.ValidationErrors);

      document.UpdateStatus(state.Value.Status, state.Value.Error, nowUtc);
    }

    await documents.SaveChangesAsync(ct);
    return Result.Success();
  }

  public static async Task<Result> CancelAsync<TDocument, TId>(this ITaxAuthority taxAuthority,
    IRepository<TDocument> documents, ElectronicDocument<TDocument, TId> document, string reason, CancellationToken ct)
    where TDocument : ElectronicDocument<TDocument, TId>
    where TId : struct, IEquatable<TId>
  {
    var allowed = document.CanBeCancelled();
    if (!allowed.IsSuccess) return allowed;

    var cancelled = await taxAuthority.CancelAsync(document.Uuid!, reason, ct);
    if (!cancelled.IsSuccess) return cancelled;

    document.MarkCancellationRequested(reason);
    await documents.SaveChangesAsync(CancellationToken.None);
    return Result.Success();
  }
}
