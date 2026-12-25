namespace BookStore.UseCases.Tax;

public interface IVatReportQueryService
{
  Task<VatReportDto> GetAsync(DateOnly from, DateOnly to, CancellationToken ct);
}

public record GetVatReportQuery(DateOnly From, DateOnly To) : IQuery<Result<VatReportDto>>;

public class GetVatReportHandler(IVatReportQueryService queries) : IQueryHandler<GetVatReportQuery, Result<VatReportDto>>
{
  public async ValueTask<Result<VatReportDto>> Handle(GetVatReportQuery query, CancellationToken ct) =>
    await queries.GetAsync(query.From, query.To, ct);
}
