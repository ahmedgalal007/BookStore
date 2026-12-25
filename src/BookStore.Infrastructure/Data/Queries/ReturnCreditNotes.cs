using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Data.Queries;

/// <summary>Where some returns stand at the tax authority.</summary>
internal class ReturnCreditNotes
{
  private readonly Dictionary<CustomerReturnId, ElectronicCreditNote> _byReturn;
  private readonly HashSet<InvoiceId> _acceptedInvoices;

  private ReturnCreditNotes(Dictionary<CustomerReturnId, ElectronicCreditNote> byReturn,
    HashSet<InvoiceId> acceptedInvoices)
  {
    _byReturn = byReturn;
    _acceptedInvoices = acceptedInvoices;
  }

  public static async Task<ReturnCreditNotes> LoadAsync(AppDbContext db, ITaxAuthority taxAuthority,
    IReadOnlyCollection<CustomerReturn> returns, CancellationToken ct)
  {
    if (returns.Count == 0) return new([], []);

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
    return new(creditNotes, acceptedInvoices.ToHashSet());
  }

  public ElectronicCreditNote? Find(CustomerReturnId returnId) => _byReturn.GetValueOrDefault(returnId);

  public bool IsMissingFor(CustomerReturn customerReturn) =>
    customerReturn.Status == ReturnStatus.Received && _acceptedInvoices.Contains(customerReturn.InvoiceId)
      && Find(customerReturn.Id)?.Status.IsActive != true;
}
