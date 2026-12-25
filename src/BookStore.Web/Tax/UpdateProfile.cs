using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Staff;
using BookStore.UseCases.Tax;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Tax;

public class UpdateProfile(IMediator mediator)
  : Endpoint<UpdateTaxProfileRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Tax/Profile");
    Permissions(StaffPermissions.TaxManage);
    Tags("Tax");
    Summary(s =>
    {
      s.Summary = "Change the company's tax details";
      s.Description = "Pending orders follow the new details when they are confirmed. Existing invoices keep their VAT.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateTaxProfileRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new UpdateTaxProfileCommand(
      request.ChargesVat,
      request.StandardRate,
      request.IsShippingVatable,
      request.CompanyName,
      request.RegistrationNumber,
      request.BranchId,
      request.ActivityCode,
      PostalAddress.From(request.Governorate, request.City, request.Street, request.BuildingNumber),
      request.BookItemCode,
      request.ShippingItemCode,
      request.NationalIdThreshold,
      request.IssuesReceipts), ct);
    return result.ToNoContent();
  }
}

public class UpdateTaxProfileRequest
{
  /// <summary>True once the company is registered for VAT</summary>
  public bool ChargesVat { get; set; }

  /// <summary>In percent</summary>
  public decimal StandardRate { get; set; } = TaxProfile.DefaultStandardRate;
  public bool IsShippingVatable { get; set; }
  public string? CompanyName { get; set; }

  /// <summary>The 9 digits on the tax card</summary>
  public string? RegistrationNumber { get; set; }

  /// <summary>0 for the head office</summary>
  public string? BranchId { get; set; }

  /// <summary>The company's activity at the tax authority, such as 4761</summary>
  public string? ActivityCode { get; set; }
  public string? Governorate { get; set; }
  public string? City { get; set; }
  public string? Street { get; set; }
  public string? BuildingNumber { get; set; }

  /// <summary>For books without a code of their own</summary>
  public string? BookItemCode { get; set; }
  public string? ShippingItemCode { get; set; }

  /// <summary>In EGP. From this invoice total on, a person must give a national ID</summary>
  public decimal NationalIdThreshold { get; set; } = TaxProfile.DefaultNationalIdThreshold;

  /// <summary>
  /// True once the tax authority has named the company for e-receipts. Sales to persons delivered from then on get
  /// one by themselves
  /// </summary>
  public bool IssuesReceipts { get; set; }
}

public class UpdateTaxProfileValidator : Validator<UpdateTaxProfileRequest>
{
  public UpdateTaxProfileValidator()
  {
    RuleFor(x => x.StandardRate).InclusiveBetween(0, 100).PrecisionScale(5, 2, true);
    RuleFor(x => x.CompanyName).MaximumLength(TaxProfile.CompanyNameMaxLength);
    RuleFor(x => x.RegistrationNumber).MaximumLength(TaxProfile.CodeMaxLength);
    RuleFor(x => x.BranchId).MaximumLength(TaxProfile.CodeMaxLength);
    RuleFor(x => x.ActivityCode).MaximumLength(TaxProfile.CodeMaxLength);
    RuleFor(x => x.Governorate).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.City).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.Street).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.BuildingNumber).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.BookItemCode).MaximumLength(ItemCode.MaxLength);
    RuleFor(x => x.ShippingItemCode).MaximumLength(ItemCode.MaxLength);
    RuleFor(x => x.NationalIdThreshold).InclusiveBetween(0, ValidationRules.MaxAmount);
  }
}
