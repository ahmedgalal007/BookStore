using BookStore.UseCases.Sales;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Sales;

public class GetReport(IMediator mediator)
  : Endpoint<GetSalesReportRequest,
             Results<Ok<SalesReportDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Sales/Report");
    Permissions(StaffPermissions.SalesView);
    Tags("Sales");
    Summary(s =>
    {
      s.Summary = "Get the sales report";
      s.Description = "Totals in EGP between two days, both included, with sales by publisher and the top books.";
    });
  }

  public override async Task<Results<Ok<SalesReportDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetSalesReportRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetSalesReportQuery(request.From, request.To), ct);
    return result.ToOk();
  }
}

public class GetSalesReportRequest
{
  public DateOnly From { get; set; }
  public DateOnly To { get; set; }
}

public class GetSalesReportValidator : Validator<GetSalesReportRequest>
{
  public GetSalesReportValidator()
  {
    RuleFor(x => x.From).GreaterThan(new DateOnly(2000, 1, 1));
    RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).LessThan(new DateOnly(2200, 1, 1));
  }
}
