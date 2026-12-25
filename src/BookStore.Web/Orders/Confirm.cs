using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Orders;

public class Confirm(IMediator mediator)
  : Endpoint<ConfirmOrderRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Orders/{Id:int:min(1)}/Confirm");
    Permissions(StaffPermissions.OrdersManage);
    Tags("Orders");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Confirm an order";
      s.Description = "Takes the copies out of the stock and issues the invoice. Returns the invoice's id.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ConfirmOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ConfirmOrderCommand(OrderId.From(request.Id)), ct);
    return result.ToCreated("/Invoices", invoiceId => invoiceId.Value);
  }
}

public class ConfirmOrderRequest
{
  public int Id { get; set; }
}
