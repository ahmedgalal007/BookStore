namespace BookStore.UseCases.Staff;

public record ListStaffQuery(string? Search, int Page, int PerPage) : IQuery<Result<PagedResult<StaffMemberDto>>>;

public class ListStaffHandler(IStaffAccounts accounts) : IQueryHandler<ListStaffQuery, Result<PagedResult<StaffMemberDto>>>
{
  public async ValueTask<Result<PagedResult<StaffMemberDto>>> Handle(ListStaffQuery query, CancellationToken ct) =>
    await accounts.ListAsync(query.Search, query.Page, query.PerPage, ct);
}
