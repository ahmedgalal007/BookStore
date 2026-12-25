using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Returns;

namespace BookStore.Infrastructure.Data.Queries;

public class ReturnQueryService(AppDbContext db, ITaxAuthority taxAuthority) : IReturnQueryService
{
  public async Task<UseCases.PagedResult<ReturnDto>> ListAsync(ReturnStatus? status, int page, int perPage,
    CancellationToken ct)
  {
    var returns = db.CustomerReturns.AsNoTracking();
    if (status is not null) returns = returns.Where(r => r.Status == status);

    var result = await returns.OrderByDescending(r => r.Id).ToPagedResultAsync(page, perPage, ct);

    var orderIds = result.Items.Select(r => r.OrderId).Distinct().ToList();
    var orders = await db.Orders.AsNoTracking().Where(o => orderIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, ct);
    var customerIds = orders.Values.Select(o => o.CustomerId).Distinct().ToList();
    var customerNames = await db.Customers.Where(c => customerIds.Contains(c.Id))
      .Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name, ct);

    var creditNotes = await ReturnCreditNotes.LoadAsync(db, taxAuthority, result.Items, ct);
    var items = result.Items.Select(customerReturn =>
    {
      var order = orders[customerReturn.OrderId];
      return ToDto(customerReturn, order, customerNames[order.CustomerId], creditNotes);
    }).ToList();

    return new(items, result.Page, result.PerPage, result.TotalCount, result.TotalPages);
  }

  internal static ReturnDto ToDto(CustomerReturn customerReturn, Order order, string customerName,
    ReturnCreditNotes creditNotes) =>
    new(
      customerReturn.Id.Value,
      DocumentNumber.ForReturn(customerReturn.Id.Value),
      order.Id.Value,
      DocumentNumber.ForOrder(order.Id.Value),
      customerReturn.InvoiceId.Value,
      customerName,
      customerReturn.Status.Name,
      customerReturn.Reason.Name,
      customerReturn.Notes,
      customerReturn.CreatedAtUtc,
      customerReturn.ReceivedAtUtc,
      order.Currency.Name,
      customerReturn.Credit,
      customerReturn.CreditVat,
      creditNotes.IsMissingFor(customerReturn),
      creditNotes.Find(customerReturn.Id) is { } creditNote ? ElectronicDocumentDto.From(creditNote) : null,
      customerReturn.Lines.Select(line => new ReturnLineDto(line.BookId.Value,
        order.Lines.Single(l => l.BookId == line.BookId).Title, line.Quantity, line.RestockedQuantity,
        line.DamagedQuantity, line.Credit, line.CreditVat)).ToList());
}
