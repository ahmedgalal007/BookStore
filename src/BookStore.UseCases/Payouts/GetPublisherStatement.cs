using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Payouts;

public record GetPublisherStatementQuery(PublisherId PublisherId, DateOnly From, DateOnly To)
  : IQuery<Result<PublisherStatementDto>>;

public class GetPublisherStatementHandler(IPayoutQueryService queries, TimeProvider clock)
  : IQueryHandler<GetPublisherStatementQuery, Result<PublisherStatementDto>>
{
  public async ValueTask<Result<PublisherStatementDto>> Handle(GetPublisherStatementQuery query, CancellationToken ct) =>
    await queries.GetStatementAsync(query.PublisherId, query.From, query.To,
      BusinessCalendar.DayOf(clock.GetUtcNow().UtcDateTime), ct) is { } statement ? statement : Result.NotFound();
}
