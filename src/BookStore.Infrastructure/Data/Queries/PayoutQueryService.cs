using BookStore.Core.CurrencyAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Payouts;

namespace BookStore.Infrastructure.Data.Queries;

public class PayoutQueryService(AppDbContext db) : IPayoutQueryService
{
  private IQueryable<PublisherEarning> Earnings =>
    db.PublisherEarnings.AsNoTracking().Where(e => e.Invoice!.Status != InvoiceStatus.Void);

  private IQueryable<Payout> ValidPayouts => db.Payouts.AsNoTracking().Where(p => p.CancelledAtUtc == null);

  public async Task<UseCases.PagedResult<PublisherBalanceDto>> ListBalancesAsync(string? search, DateOnly today,
    int page, int perPage, CancellationToken ct)
  {
    var publishers = db.Publishers.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
      var text = search.Trim().ToLower();
      publishers = publishers.Where(p => p.Name.ToLower().Contains(text));
    }

    return await ToBalances(publishers, today).ToPagedResultAsync(page, perPage, ct);
  }

  public async Task<decimal> GetBalanceAsync(PublisherId publisherId, CancellationToken ct) =>
    await Earnings.Where(e => e.PublisherId == publisherId).SumAsync(e => e.Amount, ct)
    - await ValidPayouts.Where(p => p.PublisherId == publisherId).SumAsync(p => p.Amount, ct);

  public async Task<PublisherStatementDto?> GetStatementAsync(PublisherId publisherId, DateOnly from, DateOnly to,
    DateOnly today, CancellationToken ct)
  {
    var publisher = await db.Publishers.AsNoTracking().SingleOrDefaultAsync(p => p.Id == publisherId, ct);
    if (publisher is null) return null;

    var start = BusinessCalendar.StartOfDayUtc(from);
    var end = BusinessCalendar.StartOfDayUtc(to.AddDays(1));
    var balance = await ToBalances(db.Publishers.AsNoTracking().Where(p => p.Id == publisherId), today).SingleAsync(ct);

    var earnings = Earnings.Where(e => e.PublisherId == publisherId);
    var opening = await earnings.Where(e => e.EarnedAtUtc < start).SumAsync(e => e.Amount, ct)
      - await ValidPayouts.Where(p => p.PublisherId == publisherId && p.PaidOn < from).SumAsync(p => p.Amount, ct);

    var movements = await earnings
      .Where(e => e.EarnedAtUtc >= start && e.EarnedAtUtc < end)
      .GroupBy(e => new { e.BookId, IsReturn = e.Copies < 0 })
      .Select(g => new { g.Key.BookId, g.Key.IsReturn, Copies = g.Sum(e => e.Copies), Amount = g.Sum(e => e.Amount) })
      .Join(db.Books, m => m.BookId, b => b.Id, (m, b) => new { m.BookId, b.Title, m.IsReturn, m.Copies, m.Amount })
      .ToListAsync(ct);

    var books = movements
      .GroupBy(m => (m.BookId, m.Title))
      .Select(g => new StatementBookDto(g.Key.BookId.Value, g.Key.Title,
        g.Where(m => !m.IsReturn).Sum(m => m.Copies), -g.Where(m => m.IsReturn).Sum(m => m.Copies),
        g.Sum(m => m.Amount)))
      .OrderByDescending(book => book.Amount).ThenBy(book => book.BookId)
      .ToList();

    var payouts = await db.Payouts.AsNoTracking()
      .Where(p => p.PublisherId == publisherId && p.PaidOn >= from && p.PaidOn <= to)
      .OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.Id)
      .Select(p => new PayoutDto(p.Id.Value, p.Amount, p.Method.Name, p.Reference, p.PaidOn, p.CancelledAtUtc != null))
      .ToListAsync(ct);

    var sold = movements.Where(m => !m.IsReturn).Sum(m => m.Amount);
    var returned = -movements.Where(m => m.IsReturn).Sum(m => m.Amount);
    var paid = payouts.Where(p => !p.IsCancelled).Sum(p => p.Amount);

    return new PublisherStatementDto(balance,
      new PayoutTermsDto(publisher.SharePercent, publisher.ShareBasis.Name, publisher.PaymentDays),
      from, to, opening, sold, returned, paid, opening + sold - returned - paid, books, payouts);
  }

  private IQueryable<PublisherBalanceDto> ToBalances(IQueryable<Publisher> publishers, DateOnly today) =>
    publishers
      .Select(p => new
      {
        Publisher = p,
        Earned = Earnings.Where(e => e.PublisherId == p.Id).Sum(e => e.Amount),
        EarnedAndDue = Earnings.Where(e => e.PublisherId == p.Id && e.DueOn <= today).Sum(e => e.Amount),
        Paid = ValidPayouts.Where(o => o.PublisherId == p.Id).Sum(o => o.Amount)
      })
      .OrderByDescending(x => x.EarnedAndDue - x.Paid > 0 ? x.EarnedAndDue - x.Paid : 0)
      .ThenByDescending(x => x.Earned - x.Paid)
      .ThenBy(x => x.Publisher.Name).ThenBy(x => x.Publisher.Id)
      .Select(x => new PublisherBalanceDto(
        x.Publisher.Id.Value,
        x.Publisher.Name,
        Currency.Base.Name,
        x.Earned,
        x.Paid,
        x.Earned - x.Paid,
        x.EarnedAndDue - x.Paid > 0 ? x.EarnedAndDue - x.Paid : 0));
}
