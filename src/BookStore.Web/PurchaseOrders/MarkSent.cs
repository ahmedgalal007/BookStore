using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class MarkSent(IMediator mediator)
  : Endpoint<MarkPurchaseOrderSentRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/PurchaseOrders/{Id:int:min(1)}/Send");
    Permissions(StaffPermissions.StockAdjust);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "Mark a draft as sent";
      s.Description = "Staff give the order to the publisher themselves: nothing is sent from here.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(MarkPurchaseOrderSentRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new MarkPurchaseOrderSentCommand(PurchaseOrderId.From(request.Id),
      request.ExpectedOn), ct);
    return result.ToNoContent();
  }
}

public class MarkPurchaseOrderSentRequest
{
  public int Id { get; set; }

  /// <summary>The day on which the publisher should deliver, if one was agreed</summary>
  public DateOnly? ExpectedOn { get; set; }
}

public class MarkPurchaseOrderSentValidator : Validator<MarkPurchaseOrderSentRequest>
{
  public MarkPurchaseOrderSentValidator() => RuleFor(x => x.ExpectedOn).GreaterThan(new DateOnly(2000, 1, 1));
}
