using BookStore.Core.CustomerReturnAggregate;

namespace BookStore.UseCases.Returns;

public interface IReturnQueryService
{
  Task<PagedResult<ReturnDto>> ListAsync(ReturnStatus? status, int page, int perPage, CancellationToken ct);
}
