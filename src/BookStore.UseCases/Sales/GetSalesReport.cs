namespace BookStore.UseCases.Sales;

public interface ISalesReportQueryService
{
  Task<SalesReportDto> GetAsync(DateOnly from, DateOnly to, CancellationToken ct);
}

public record GetSalesReportQuery(DateOnly From, DateOnly To) : IQuery<Result<SalesReportDto>>;

public class GetSalesReportHandler(ISalesReportQueryService queries)
  : IQueryHandler<GetSalesReportQuery, Result<SalesReportDto>>
{
  public async ValueTask<Result<SalesReportDto>> Handle(GetSalesReportQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.From, query.To, ct);
}
