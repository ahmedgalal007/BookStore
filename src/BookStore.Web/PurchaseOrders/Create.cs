using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class Create(IMediator mediator)
  : Endpoint<CreatePurchaseOrderRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/PurchaseOrders");
    Permissions(StaffPermissions.StockAdjust);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "Create a purchase order";
      s.Description = "Books to order from one publisher. It starts as a draft.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreatePurchaseOrderRequest request, CancellationToken ct)
  {
    var command = new CreatePurchaseOrderCommand(PublisherId.From(request.PublisherId), request.GetItems(),
      request.Notes);
    var result = await mediator.Send(command, ct);
    return result.ToCreated("/PurchaseOrders", id => id.Value);
  }
}

public class CreatePurchaseOrderRequest : PurchaseOrderContent
{
  public int PublisherId { get; set; }
}

public class CreatePurchaseOrderValidator : Validator<CreatePurchaseOrderRequest>
{
  public CreatePurchaseOrderValidator()
  {
    RuleFor(x => x.PublisherId).GreaterThan(0);
    Include(new PurchaseOrderContentValidator());
  }
}
