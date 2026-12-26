using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases;
using BookStore.UseCases.PurchaseOrders;

namespace BookStore.Infrastructure.Data.Queries;

public class PurchaseOrderQueryService(AppDbContext db, TimeProvider clock) : IPurchaseOrderQueryService
{
  public async Task<UseCases.PagedResult<PurchaseOrderSummaryDto>> ListAsync(PurchaseOrderFilter filter, int page,
    int perPage, CancellationToken ct)
  {
    var orders = db.PurchaseOrders.AsNoTracking();
    if (filter.Status is not null) orders = orders.Where(o => o.Status == filter.Status);
    if (filter.PublisherId is { } publisherId) orders = orders.Where(o => o.PublisherId == publisherId);
    if (filter.OnlyOpen)
    {
      orders = orders.Where(o => o.Status == PurchaseOrderStatus.Draft || o.Status == PurchaseOrderStatus.Sent
        || o.Status == PurchaseOrderStatus.PartiallyReceived);
    }

    var result = await orders.OrderByDescending(o => o.Id).ToPagedResultAsync(page, perPage, ct);
    var publisherIds = result.Items.Select(o => o.PublisherId).Distinct().ToList();
    var publisherNames = await db.Publishers.Where(p => publisherIds.Contains(p.Id))
      .Select(p => new { p.Id, p.Name }).ToDictionaryAsync(p => p.Id, p => p.Name, ct);

    var items = result.Items.Select(o => new PurchaseOrderSummaryDto(
      o.Id.Value,
      DocumentNumber.ForPurchaseOrder(o.Id.Value),
      o.PublisherId.Value,
      publisherNames[o.PublisherId],
      o.Status.Name,
      o.CreatedAtUtc,
      o.SentAtUtc,
      o.ExpectedOn,
      IsLate(o),
      o.Lines.Count,
      o.Lines.Sum(line => line.Quantity),
      o.Lines.Sum(line => line.ReceivedQuantity))).ToList();
    return new(items, result.Page, result.PerPage, result.TotalCount, result.TotalPages);
  }

  public async Task<PurchaseOrderDto?> GetAsync(PurchaseOrderId id, CancellationToken ct)
  {
    var order = await db.PurchaseOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id, ct);
    if (order is null) return null;

    var publisherName = await db.Publishers.Where(p => p.Id == order.PublisherId).Select(p => p.Name).SingleAsync(ct);
    var companyName = await db.TaxProfiles.Select(profile => profile.CompanyName).FirstOrDefaultAsync(ct);
    var bookIds = order.Lines.Select(line => line.BookId).ToList();
    var books = await db.Books.Where(b => bookIds.Contains(b.Id))
      .Select(b => new { b.Id, b.Title, b.Isbn }).ToDictionaryAsync(b => b.Id, ct);

    return new(
      order.Id.Value,
      DocumentNumber.ForPurchaseOrder(order.Id.Value),
      order.PublisherId.Value,
      publisherName,
      order.Status.Name,
      order.CreatedAtUtc,
      order.SentAtUtc,
      order.ExpectedOn,
      IsLate(order),
      order.Notes,
      string.IsNullOrEmpty(companyName) ? null : companyName,
      order.Lines
        .Select(line => new PurchaseOrderLineDto(line.BookId.Value, books[line.BookId].Title, books[line.BookId].Isbn,
          line.Quantity, line.ReceivedQuantity))
        .OrderBy(line => line.Title, StringComparer.Ordinal).ThenBy(line => line.BookId).ToList());
  }

  private bool IsLate(PurchaseOrder order) =>
    (order.Status == PurchaseOrderStatus.Sent || order.Status == PurchaseOrderStatus.PartiallyReceived)
    && order.ExpectedOn < BusinessCalendar.DayOf(clock.GetUtcNow().UtcDateTime);
}
