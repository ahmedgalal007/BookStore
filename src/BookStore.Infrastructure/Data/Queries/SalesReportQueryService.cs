using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerReturnAggregate;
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

    // Kept apart, so that a refund that is due to one customer doesn't hide what another one owes.
    var outstanding = await validInvoices.Where(i => i.Total > i.CreditedAmount + i.PaidAmount)
      .SumAsync(i => (i.Total - i.CreditedAmount - i.PaidAmount) * i.ExchangeRate, ct);
    var refundsDue = await validInvoices.Where(i => i.CreditedAmount + i.PaidAmount > i.Total)
      .SumAsync(i => (i.CreditedAmount + i.PaidAmount - i.Total) * i.ExchangeRate, ct);

    // Refunds are negative payments, so a void invoice's payments add up to zero.
    var collected = await db.Invoices.AsNoTracking()
      .SelectMany(i => i.Payments, (i, p) => new { p.PaidAtUtc, Amount = p.Amount * i.ExchangeRate })
      .Where(p => p.PaidAtUtc >= start && p.PaidAtUtc < end)
      .SumAsync(p => p.Amount, ct);

    var sold = await invoices
      .SelectMany(i => i.Lines, (i, l) => new { l.BookId, l.Quantity, Amount = l.Total * i.ExchangeRate })
      .GroupBy(l => l.BookId)
      .Select(g => new { BookId = g.Key, Copies = g.Sum(l => l.Quantity), Amount = g.Sum(l => l.Amount) })
      .ToListAsync(ct);

    var returned = await db.CustomerReturns.AsNoTracking()
      .Where(r => r.Status == ReturnStatus.Received && r.ReceivedAtUtc >= start && r.ReceivedAtUtc < end)
      .Join(db.Invoices, r => r.InvoiceId, i => i.Id, (r, i) => new { r.Lines, i.ExchangeRate })
      .SelectMany(r => r.Lines, (r, l) => new
      {
        l.BookId,
        Quantity = l.RestockedQuantity + l.DamagedQuantity,
        Amount = l.Credit * r.ExchangeRate,
        Vat = l.CreditVat * r.ExchangeRate
      })
      .GroupBy(l => l.BookId)
      .Select(g => new
      {
        BookId = g.Key,
        Copies = g.Sum(l => l.Quantity),
        Amount = g.Sum(l => l.Amount),
        Vat = g.Sum(l => l.Vat)
      })
      .ToListAsync(ct);

    var netByBook = sold.Concat(returned.Select(r => new { r.BookId, Copies = -r.Copies, Amount = -r.Amount }))
      .GroupBy(row => row.BookId)
      .ToDictionary(g => g.Key, g => (Copies: g.Sum(row => row.Copies), Amount: g.Sum(row => row.Amount)));
    var bookIds = netByBook.Keys.ToList();
    var sales = (await db.Books.Where(b => bookIds.Contains(b.Id))
        .Join(db.Publishers, b => b.PublisherId, p => p.Id,
          (b, p) => new { BookId = b.Id, b.Title, b.PublisherId, PublisherName = p.Name })
        .ToListAsync(ct))
      .Select(b => new
      {
        b.BookId, b.Title, b.PublisherId, b.PublisherName, netByBook[b.BookId].Copies, netByBook[b.BookId].Amount
      })
      .ToList();

    var topBooks = sales
      .Where(s => s.Copies > 0)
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

    return new SalesReportDto(from, to, Currency.Base.Name, invoiceCount, sold.Sum(s => s.Copies),
      Currency.Base.Round(invoiced), Currency.Base.Round(collected), Currency.Base.Round(outstanding),
      returned.Sum(r => r.Copies), Currency.Base.Round(returned.Sum(r => r.Amount + r.Vat)), Currency.Base.Round(refundsDue),
      byPublisher, topBooks);
  }
}
