namespace BookStore.UseCases.Activity;

public interface IActivityQueryService
{
  /// <summary>The latest first.</summary>
  Task<PagedResult<ActivityDto>> ListAsync(ActivityFilter filter, int page, int perPage, CancellationToken ct);

  /// <summary>Everyone with a staff account, also those whose account is off.</summary>
  Task<IReadOnlyList<ActivityPersonDto>> ListPeopleAsync(CancellationToken ct);
}
