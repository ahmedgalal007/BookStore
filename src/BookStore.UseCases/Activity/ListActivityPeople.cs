namespace BookStore.UseCases.Activity;

public record ListActivityPeopleQuery : IQuery<Result<IReadOnlyList<ActivityPersonDto>>>;

public class ListActivityPeopleHandler(IActivityQueryService queries)
  : IQueryHandler<ListActivityPeopleQuery, Result<IReadOnlyList<ActivityPersonDto>>>
{
  public async ValueTask<Result<IReadOnlyList<ActivityPersonDto>>> Handle(ListActivityPeopleQuery query,
    CancellationToken ct) => Result.Success(await queries.ListPeopleAsync(ct));
}
