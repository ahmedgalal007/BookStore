using BookStore.Core.CustomerAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Customers;

public class SetTaxDetails(IMediator mediator)
  : Endpoint<SetTaxDetailsRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Customers/{Id:int:min(1)}/TaxDetails");
    Permissions(StaffPermissions.CustomersManage);
    Tags("Customers");
    Summary(s =>
    {
      s.Summary = "Set a customer's tax details";
      s.Description = "What an e-invoice needs to know about the buyer. Sales to a Foreigner are exports.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SetTaxDetailsRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SetCustomerTaxDetailsCommand(CustomerId.From(request.Id),
      TaxpayerType.FromName(request.Type), request.TaxId, request.Country,
      PostalAddress.From(request.Governorate, request.City, request.Street, request.BuildingNumber)), ct);
    return result.ToNoContent();
  }
}

public class SetTaxDetailsRequest
{
  public int Id { get; set; }

  /// <summary>Business, Person or Foreigner</summary>
  public string Type { get; set; } = TaxpayerType.Business.Name;

  /// <summary>9 digits for a business, 14 for a person, any VAT number for a foreigner</summary>
  public string? TaxId { get; set; }

  /// <summary>Two letters, such as SA. EG when empty</summary>
  public string? Country { get; set; }
  public string? Governorate { get; set; }
  public string? City { get; set; }
  public string? Street { get; set; }
  public string? BuildingNumber { get; set; }
}

public class SetTaxDetailsValidator : Validator<SetTaxDetailsRequest>
{
  public SetTaxDetailsValidator()
  {
    RuleFor(x => x.Type).NotEmpty().NameOf<SetTaxDetailsRequest, TaxpayerType>();
    RuleFor(x => x.TaxId).MaximumLength(CustomerTaxDetails.TaxIdMaxLength);
    RuleFor(x => x.Governorate).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.City).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.Street).MaximumLength(PostalAddress.PartMaxLength);
    RuleFor(x => x.BuildingNumber).MaximumLength(PostalAddress.PartMaxLength);
  }
}
