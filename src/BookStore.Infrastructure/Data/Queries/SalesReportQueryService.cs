using BookStore.Core.CurrencyAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Sales;

namespace BookStore.Infrastructure.Data.Queries;

public class SalesReportQueryService(AppDbContext db) : ISalesReportQueryService
{
  private const int TopBookCount = 10;

  public async Task<SalesReportDto> GetAsync(DateOnly from, DateOnly to, CancellationToken ct)
  {
    var start = BusinessCalendar.StartOfDayUtc(from);
    var end = BusinessCalendar.StartOfDayUtc(to.AddDays(1));

    var validInvoices = db.Invoices.AsNoTracking().Where(i => i.Status != InvoiceStatus.Void);
    var invoices = validInvoices.Where(i => i.IssuedAtUtc >= start && i.IssuedAtUtc < end);

    var invoiceCount = await invoices.CountAsync(ct);
    var invoiced = await invoices.SumAsync(i => i.Total * i.ExchangeRate, ct);
    var outstanding = await validInvoices.SumAsync(i => (i.Total - i.PaidAmount) * i.ExchangeRate, ct);

    // Refunds are negative payments, so a void invoice's payments add up to zero.
    var collected = await db.Invoices.AsNoTracking()
      .SelectMany(i => i.Payments, (i, p) => new { p.PaidAtUtc, Amount = p.Amount * i.ExchangeRate })
      .Where(p => p.PaidAtUtc >= start && p.PaidAtUtc < end)
      .SumAsync(p => p.Amount, ct);

    var sales = await invoices
      .SelectMany(i => i.Lines, (i, l) => new { l.BookId, l.Quantity, Amount = l.Total * i.ExchangeRate })
      .GroupBy(l => l.BookId)
      .Select(g => new { BookId = g.Key, Copies = g.Sum(l => l.Quantity), Amount = g.Sum(l => l.Amount) })
      .Join(db.Books, s => s.BookId, b => b.Id,
        (s, b) => new { s.BookId, b.Title, b.PublisherId, s.Copies, s.Amount })
      .Join(db.Publishers, s => s.PublisherId, p => p.Id,
        (s, p) => new { s.BookId, s.Title, s.PublisherId, PublisherName = p.Name, s.Copies, s.Amount })
      .ToListAsync(ct);

    var topBooks = sales
      .OrderByDescending(s => s.Amount)
      .Take(TopBookCount)
      .Select(s => new SalesRowDto(s.BookId.Value, s.Title, s.Copies, Currency.Base.Round(s.Amount)))
      .ToList();

    var byPublisher = sales
      .GroupBy(s => (s.PublisherId, s.PublisherName))
      .Select(g => new SalesRowDto(g.Key.PublisherId.Value, g.Key.PublisherName, g.Sum(s => s.Copies),
        Currency.Base.Round(g.Sum(s => s.Amount))))
      .OrderByDescending(row => row.Amount)
      .ToList();

    return new SalesReportDto(from, to, Currency.Base.Name, invoiceCount, sales.Sum(s => s.Copies),
      Currency.Base.Round(invoiced), Currency.Base.Round(collected), Currency.Base.Round(outstanding),
      byPublisher, topBooks);
  }
}
