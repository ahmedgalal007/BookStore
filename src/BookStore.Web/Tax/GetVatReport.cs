using BookStore.UseCases.Staff;
using BookStore.UseCases.Tax;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Tax;

public class GetVatReport(IMediator mediator)
  : Endpoint<GetVatReportRequest,
             Results<Ok<VatReportDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Tax/VatReport");
    Permissions(StaffPermissions.SalesView);
    Tags("Tax");
    Summary(s =>
    {
      s.Summary = "Get the VAT report";
      s.Description = "Sales and VAT in EGP between two days, both included, by treatment. For the monthly VAT return.";
    });
  }

  public override async Task<Results<Ok<VatReportDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetVatReportRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetVatReportQuery(request.From, request.To), ct);
    return result.ToOk();
  }
}

public class GetVatReportRequest
{
  public DateOnly From { get; set; }
  public DateOnly To { get; set; }
}

public class GetVatReportValidator : Validator<GetVatReportRequest>
{
  public GetVatReportValidator()
  {
    RuleFor(x => x.From).GreaterThan(new DateOnly(2000, 1, 1));
    RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).LessThan(new DateOnly(2200, 1, 1));
  }
}
