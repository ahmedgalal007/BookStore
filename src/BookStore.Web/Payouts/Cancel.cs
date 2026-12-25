using BookStore.Core.PayoutAggregate;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Payouts;

public class Cancel(IMediator mediator)
  : Endpoint<CancelPayoutRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Payouts/{Id:int:min(1)}/Cancel");
    Permissions(StaffPermissions.PayoutsManage);
    Tags("Payouts");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel a payout";
      s.Description = "For one recorded by mistake. It stays on the statement, and its amount is owed again.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelPayoutRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelPayoutCommand(PayoutId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class CancelPayoutRequest
{
  public int Id { get; set; }
}
