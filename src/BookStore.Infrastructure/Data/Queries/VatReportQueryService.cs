using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases;
using BookStore.UseCases.Tax;

namespace BookStore.Infrastructure.Data.Queries;

public class VatReportQueryService(AppDbContext db) : IVatReportQueryService
{
  public async Task<VatReportDto> GetAsync(DateOnly from, DateOnly to, CancellationToken ct)
  {
    var start = BusinessCalendar.StartOfDayUtc(from);
    var end = BusinessCalendar.StartOfDayUtc(to.AddDays(1));
    var invoices = db.Invoices.AsNoTracking()
      .Where(i => i.Status != InvoiceStatus.Void && i.IssuedAtUtc >= start && i.IssuedAtUtc < end);

    var books = await invoices
      .SelectMany(i => i.Lines, (i, l) => new
      {
        l.VatTreatment,
        l.VatRate,
        Sales = l.Total * i.ExchangeRate,
        Vat = l.Vat * i.ExchangeRate
      })
      .GroupBy(l => new { l.VatTreatment, l.VatRate })
      .Select(g => new { g.Key.VatTreatment, g.Key.VatRate, Sales = g.Sum(l => l.Sales), Vat = g.Sum(l => l.Vat) })
      .ToListAsync(ct);

    var shipping = await invoices
      .Where(i => i.ShippingFee > 0)
      .Select(i => new
      {
        VatTreatment = i.ShippingVatTreatment,
        VatRate = i.ShippingVatRate,
        Sales = i.ShippingFee * i.ExchangeRate,
        Vat = i.ShippingVat * i.ExchangeRate
      })
      .GroupBy(s => new { s.VatTreatment, s.VatRate })
      .Select(g => new { g.Key.VatTreatment, g.Key.VatRate, Sales = g.Sum(s => s.Sales), Vat = g.Sum(s => s.Vat) })
      .ToListAsync(ct);

    // Returns count in the period they came back, whenever the invoice was issued.
    var returned = await db.CustomerReturns.AsNoTracking()
      .Where(r => r.Status == ReturnStatus.Received && r.ReceivedAtUtc >= start && r.ReceivedAtUtc < end)
      .SelectMany(r => r.Lines, (r, l) => new { r.InvoiceId, l.BookId, l.Credit, l.CreditVat })
      .Join(db.Invoices.SelectMany(i => i.Lines,
          (i, l) => new { InvoiceId = i.Id, l.BookId, l.VatTreatment, l.VatRate, i.ExchangeRate }),
        r => new { r.InvoiceId, r.BookId }, l => new { l.InvoiceId, l.BookId },
        (r, l) => new
        {
          l.VatTreatment,
          l.VatRate,
          Sales = -r.Credit * l.ExchangeRate,
          Vat = -r.CreditVat * l.ExchangeRate
        })
      .GroupBy(l => new { l.VatTreatment, l.VatRate })
      .Select(g => new { g.Key.VatTreatment, g.Key.VatRate, Sales = g.Sum(l => l.Sales), Vat = g.Sum(l => l.Vat) })
      .ToListAsync(ct);

    var rows = books.Concat(shipping).Concat(returned)
      .GroupBy(row => (row.VatTreatment, row.VatRate))
      .OrderBy(g => g.Key.VatTreatment.Value).ThenBy(g => g.Key.VatRate)
      .Select(g => new VatReportRowDto(g.Key.VatTreatment.Name, g.Key.VatRate,
        Currency.Base.Round(g.Sum(row => row.Sales)), Currency.Base.Round(g.Sum(row => row.Vat))))
      .ToList();

    // The totals add up the rounded rows, so that the report agrees with itself.
    return new VatReportDto(from, to, Currency.Base.Name, await invoices.CountAsync(ct),
      rows.Sum(row => row.Sales), rows.Sum(row => row.Vat), rows);
  }
}
