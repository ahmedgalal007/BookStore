using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Data.Queries;

/// <summary>Where some returns stand at the tax authority.</summary>
internal class ReturnDocuments
{
  private readonly Dictionary<CustomerReturnId, ElectronicCreditNote> _byReturn;
  private readonly HashSet<InvoiceId> _acceptedInvoices;
  private readonly List<ElectronicReceipt> _receipts;

  private ReturnDocuments(Dictionary<CustomerReturnId, ElectronicCreditNote> byReturn,
    HashSet<InvoiceId> acceptedInvoices, List<ElectronicReceipt> receipts)
  {
    _byReturn = byReturn;
    _acceptedInvoices = acceptedInvoices;
    _receipts = receipts;
  }

  public static async Task<ReturnDocuments> LoadAsync(AppDbContext db, ITaxAuthority taxAuthority,
    IReceiptAuthority receiptAuthority, IReadOnlyCollection<CustomerReturn> returns, CancellationToken ct)
  {
    if (returns.Count == 0) return new([], [], []);

    var isProduction = taxAuthority.IsProduction;
    var returnIds = returns.Select(r => r.Id).ToList();
    var invoiceIds = returns.Select(r => r.InvoiceId).Distinct().ToList();

    var creditNotes = await db.ElectronicCreditNotes.AsNoTracking()
      .Where(d => d.IsProduction == isProduction && returnIds.Contains(d.ReturnId))
      .ToDictionaryAsync(d => d.ReturnId, ct);
    var acceptedInvoices = await db.ElectronicInvoices
      .Where(d => d.IsProduction == isProduction && d.Status == ElectronicInvoiceStatus.Valid
        && invoiceIds.Contains(d.InvoiceId))
      .Select(d => d.InvoiceId).ToListAsync(ct);

    // Those of the sales too.
    var areReceiptsProduction = receiptAuthority.IsProduction;
    var receipts = await db.ElectronicReceipts.AsNoTracking()
      .Where(r => r.IsProduction == areReceiptsProduction && invoiceIds.Contains(r.InvoiceId)).ToListAsync(ct);
    return new(creditNotes, acceptedInvoices.ToHashSet(), receipts);
  }

  public ElectronicCreditNote? FindCreditNote(CustomerReturnId returnId) => _byReturn.GetValueOrDefault(returnId);

  public bool IsCreditNoteMissing(CustomerReturn customerReturn) =>
    customerReturn.Status == ReturnStatus.Received && _acceptedInvoices.Contains(customerReturn.InvoiceId)
      && FindCreditNote(customerReturn.Id)?.Status.IsActive != true;

  public ElectronicReceipt? FindReceipt(CustomerReturnId returnId) =>
    _receipts.SingleOrDefault(receipt => receipt.ReturnId == returnId);

  public bool IsReceiptMissing(CustomerReturn customerReturn) =>
    customerReturn.Status == ReturnStatus.Received
      && _receipts.Any(receipt => receipt.InvoiceId == customerReturn.InvoiceId && receipt.ReturnId is null
        && receipt.Status == ElectronicInvoiceStatus.Valid)
      && FindReceipt(customerReturn.Id)?.Status.IsActive != true;
}
