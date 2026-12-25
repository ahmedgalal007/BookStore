using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Returns;

public class Cancel(IMediator mediator)
  : Endpoint<CancelReturnRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/Cancel");
    Permissions(StaffPermissions.OrdersManage);
    Tags("Returns");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel a return";
      s.Description = "Only before the books are received. The customer can return them later.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelReturnRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelReturnCommand(CustomerReturnId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class CancelReturnRequest
{
  public int Id { get; set; }
}
