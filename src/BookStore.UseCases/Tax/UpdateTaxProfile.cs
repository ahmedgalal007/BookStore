using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.Tax;

/// <summary>Changes the company's tax details. Orders that are already confirmed keep their VAT.</summary>
public record UpdateTaxProfileCommand(
  bool ChargesVat,
  decimal StandardRate,
  bool IsShippingVatable,
  string? CompanyName,
  string? RegistrationNumber,
  string? BranchId,
  string? ActivityCode,
  PostalAddress Address,
  string? BookItemCode,
  string? ShippingItemCode,
  decimal NationalIdThreshold,
  bool IssuesReceipts) : ICommand<Result>;

public class UpdateTaxProfileHandler(IRepository<TaxProfile> profiles, TimeProvider clock)
  : ICommandHandler<UpdateTaxProfileCommand, Result>
{
  public async ValueTask<Result> Handle(UpdateTaxProfileCommand command, CancellationToken ct)
  {
    var existing = await profiles.GetByIdAsync(TaxProfile.OnlyId, ct);
    var profile = existing ?? new TaxProfile();

    profile.SetVat(command.ChargesVat, command.StandardRate, command.IsShippingVatable);
    var company = profile.SetCompany(command.CompanyName, command.RegistrationNumber, command.BranchId,
      command.ActivityCode, command.Address);
    if (!company.IsSuccess) return company;

    var codes = profile.SetElectronicInvoicing(command.BookItemCode, command.ShippingItemCode,
      command.NationalIdThreshold);
    if (!codes.IsSuccess) return codes;

    profile.SetReceipts(command.IssuesReceipts, clock.GetUtcNow().UtcDateTime);

    if (existing is null) await profiles.AddAsync(profile, ct);
    else await profiles.SaveChangesAsync(ct);
    return Result.Success();
  }
}
