using BookStore.Core.TaxAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.UseCases.Tax;

public record GetTaxProfileQuery : IQuery<Result<TaxProfileDto>>;

public class GetTaxProfileHandler(IReadRepository<TaxProfile> profiles, ITaxAuthority taxAuthority,
  IReceiptAuthority receiptAuthority)
  : IQueryHandler<GetTaxProfileQuery, Result<TaxProfileDto>>
{
  public async ValueTask<Result<TaxProfileDto>> Handle(GetTaxProfileQuery query, CancellationToken ct) =>
    TaxProfileDto.From(await profiles.GetOrDefaultAsync(ct), taxAuthority.Connection, receiptAuthority.Connection);
}
