using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Inventory;

namespace BookStore.Infrastructure.Data.Queries;

public class InventoryQueryService(AppDbContext db) : IInventoryQueryService
{
  public async Task<UseCases.PagedResult<InventoryItemDto>> ListAsync(InventoryFilter filter, int page, int perPage,
    CancellationToken ct)
  {
    var books = db.Books.AsNoTracking();
    if (filter.PublisherId is { } publisherId) books = books.Where(b => b.PublisherId == publisherId);
    if (filter.OnlyLow) books = books.Where(b => b.IsActive && b.StockQuantity <= b.LowStockLevel);
    if (!string.IsNullOrWhiteSpace(filter.Search))
    {
      var text = filter.Search.Trim().ToLower();
      books = books.Where(b => b.Title.ToLower().Contains(text)
        || (b.Author != null && b.Author.ToLower().Contains(text))
        || (b.Isbn != null && b.Isbn.Contains(text)));
    }

    return await books.OrderBy(b => b.Title).ThenBy(b => b.Id)
      .Select(b => new InventoryItemDto(
        b.Id.Value,
        b.Title,
        b.Isbn,
        b.PublisherId.Value,
        db.Publishers.Where(p => p.Id == b.PublisherId).Select(p => p.Name).Single(),
        b.IsActive,
        b.StockQuantity,
        ReservedLines.Where(line => line.BookId == b.Id).Sum(line => line.Quantity - line.ShippedQuantity),
        b.PublisherStock,
        b.PublisherStockReportedAtUtc,
        b.LowStockLevel,
        LinesOnOrder.Where(line => line.BookId == b.Id).Sum(line => line.Quantity - line.ReceivedQuantity),
        b.IsActive && b.LowStockLevel != null && b.StockQuantity <= b.LowStockLevel))
      .ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<UseCases.PagedResult<PublisherInventoryDto>> ListPublishersAsync(string? search, int page,
    int perPage, CancellationToken ct)
  {
    var publishers = db.Publishers.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
      var text = search.Trim().ToLower();
      publishers = publishers.Where(p => p.Name.ToLower().Contains(text));
    }

    var result = await publishers.OrderBy(p => p.Name).ThenBy(p => p.Id).ToPagedResultAsync(page, perPage, ct);
    var ids = result.Items.Select(p => p.Id).ToList();

    var stock = await db.Books.Where(b => ids.Contains(b.PublisherId))
      .GroupBy(b => b.PublisherId)
      .Select(books => new
      {
        PublisherId = books.Key,
        Titles = books.Count(),
        LowTitles = books.Count(b => b.IsActive && b.StockQuantity <= b.LowStockLevel),
        Available = books.Sum(b => b.StockQuantity),
        AtPublisher = books.Sum(b => b.PublisherStock ?? 0)
      })
      .ToDictionaryAsync(row => row.PublisherId, ct);
    var reserved = await ReservedLines
      .Join(db.Books, line => line.BookId, b => b.Id,
        (line, b) => new { b.PublisherId, Copies = line.Quantity - line.ShippedQuantity })
      .Where(row => ids.Contains(row.PublisherId))
      .GroupBy(row => row.PublisherId)
      .Select(rows => new { PublisherId = rows.Key, Copies = rows.Sum(row => row.Copies) })
      .ToDictionaryAsync(row => row.PublisherId, row => row.Copies, ct);

    var items = result.Items.Select(p =>
    {
      var row = stock.GetValueOrDefault(p.Id);
      return new PublisherInventoryDto(p.Id.Value, p.Name, row?.Titles ?? 0, row?.LowTitles ?? 0, row?.Available ?? 0,
        reserved.GetValueOrDefault(p.Id), row?.AtPublisher ?? 0);
    }).ToList();
    return new(items, result.Page, result.PerPage, result.TotalCount, result.TotalPages);
  }

  public async Task<UseCases.PagedResult<StockMovementDto>> ListMovementsAsync(StockMovementFilter filter, int page,
    int perPage, CancellationToken ct)
  {
    var movements = db.StockMovements.AsNoTracking();
    if (filter.BookId is { } bookId) movements = movements.Where(m => m.BookId == bookId);
    if (filter.PublisherId is { } publisherId)
    {
      movements = movements.Where(m => db.Books.Any(b => b.Id == m.BookId && b.PublisherId == publisherId));
    }

    if (filter.Place is not null) movements = movements.Where(m => m.Place == filter.Place);
    if (filter.Reason is not null) movements = movements.Where(m => m.Reason == filter.Reason);

    var result = await movements
      .Join(db.Books, m => m.BookId, b => b.Id, (m, b) => new { Movement = m, b.Title, b.PublisherId })
      .Join(db.Publishers, x => x.PublisherId, p => p.Id, (x, p) => new { x.Movement, x.Title, Publisher = p.Name })
      .OrderByDescending(x => x.Movement.Id)
      .ToPagedResultAsync(page, perPage, ct);

    var items = result.Items.Select(x => new StockMovementDto(
      x.Movement.Id,
      x.Movement.OccurredAtUtc,
      x.Movement.BookId.Value,
      x.Title,
      x.Publisher,
      x.Movement.Place.Name,
      x.Movement.Reason.Name,
      x.Movement.Change,
      x.Movement.Balance,
      x.Movement.OrderId?.Value,
      x.Movement.OrderId is { } orderId ? DocumentNumber.ForOrder(orderId.Value) : null,
      x.Movement.PurchaseOrderId?.Value,
      x.Movement.PurchaseOrderId is { } purchaseOrderId ? DocumentNumber.ForPurchaseOrder(purchaseOrderId.Value) : null,
      x.Movement.Note)).ToList();
    return new(items, result.Page, result.PerPage, result.TotalCount, result.TotalPages);
  }

  public Task<int> GetReservedAsync(BookId bookId, CancellationToken ct) =>
    ReservedLines.Where(line => line.BookId == bookId).SumAsync(line => line.Quantity - line.ShippedQuantity, ct);

  /// <summary>Lines of orders whose copies were taken out of the stock, but may still be on the shelf.</summary>
  private IQueryable<OrderLine> ReservedLines =>
    db.Orders.AsNoTracking()
      .Where(o => o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.PartiallyShipped)
      .SelectMany(o => o.Lines);

  /// <summary>Lines of orders that publishers have and haven't delivered in full.</summary>
  private IQueryable<PurchaseOrderLine> LinesOnOrder =>
    db.PurchaseOrders.AsNoTracking()
      .Where(o => o.Status == PurchaseOrderStatus.Sent || o.Status == PurchaseOrderStatus.PartiallyReceived)
      .SelectMany(o => o.Lines);
}
