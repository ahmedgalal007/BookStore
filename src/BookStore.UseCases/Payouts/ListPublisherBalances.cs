namespace BookStore.UseCases.Payouts;

public record ListPublisherBalancesQuery(string? Search, int Page, int PerPage)
  : IQuery<Result<PagedResult<PublisherBalanceDto>>>;

public class ListPublisherBalancesHandler(IPayoutQueryService queries, TimeProvider clock)
  : IQueryHandler<ListPublisherBalancesQuery, Result<PagedResult<PublisherBalanceDto>>>
{
  public async ValueTask<Result<PagedResult<PublisherBalanceDto>>> Handle(ListPublisherBalancesQuery query,
    CancellationToken ct) =>
    await queries.ListBalancesAsync(query.Search, BusinessCalendar.DayOf(clock.GetUtcNow().UtcDateTime), query.Page,
      query.PerPage, ct);
}
