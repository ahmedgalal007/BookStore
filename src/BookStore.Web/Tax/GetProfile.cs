using BookStore.UseCases.Staff;
using BookStore.UseCases.Tax;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Tax;

public class GetProfile(IMediator mediator)
  : EndpointWithoutRequest<Results<Ok<TaxProfileDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Tax/Profile");
    Permissions(StaffPermissions.TaxManage);
    Tags("Tax");
    Summary(s =>
    {
      s.Summary = "Get the company's tax details";
      s.Description = "electronicInvoicing is NotConfigured, Test or Production.";
    });
  }

  public override async Task<Results<Ok<TaxProfileDto>, NotFound, ProblemHttpResult>> ExecuteAsync(CancellationToken ct)
  {
    var result = await mediator.Send(new GetTaxProfileQuery(), ct);
    return result.ToOk();
  }
}
