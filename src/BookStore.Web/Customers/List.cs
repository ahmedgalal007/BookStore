using BookStore.UseCases.Customers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Customers;

public class List(IMediator mediator)
  : Endpoint<ListCustomersRequest,
             Results<Ok<UseCases.PagedResult<CustomerDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Customers");
    Permissions(StaffPermissions.StoreView);
    Tags("Customers");
    Summary(s =>
    {
      s.Summary = "List customers";
      s.Description = "Search looks in the name and phone number.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<CustomerDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListCustomersRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ListCustomersQuery(request.Search, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListCustomersRequest : PagedRequest
{
  public string? Search { get; set; }
}

public class ListCustomersValidator : PagedRequestValidator<ListCustomersRequest>
{
  public ListCustomersValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
  }
}
