using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.Tax;

public static class TaxProfileReader
{
  /// <summary>The company's tax details, or empty ones that charge no VAT.</summary>
  public static async Task<TaxProfile> GetOrDefaultAsync(this IReadRepository<TaxProfile> profiles,
    CancellationToken ct) =>
    await profiles.GetByIdAsync(TaxProfile.OnlyId, ct) ?? new TaxProfile();
}
