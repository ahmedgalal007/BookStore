using BookStore.Core.CustomerAggregate;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Customers;

public class GetById(IMediator mediator)
  : Endpoint<GetCustomerRequest,
             Results<Ok<CustomerDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Customers/{Id:int:min(1)}");
    Permissions(StaffPermissions.StoreView);
    Tags("Customers");
    Summary(s =>
    {
      s.Summary = "Get a customer";
      s.Description = "A bookstore, library or individual buyer.";
    });
  }

  public override async Task<Results<Ok<CustomerDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetCustomerRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetCustomerQuery(CustomerId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class GetCustomerRequest
{
  public int Id { get; set; }
}
