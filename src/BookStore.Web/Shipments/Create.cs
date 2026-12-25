using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using BookStore.Web.Orders;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shipments;

public class Create(IMediator mediator)
  : Endpoint<CreateShipmentRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Orders/{Id:int:min(1)}/Shipments");
    Permissions(StaffPermissions.ShipmentsManage);
    Tags("Shipments");
    Summary(s =>
    {
      s.Summary = "Prepare a shipment";
      s.Description = "For a confirmed order. Send no items to ship everything the order still needs.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateShipmentRequest request, CancellationToken ct)
  {
    var items = request.Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
    var result = await mediator.Send(new CreateShipmentCommand(OrderId.From(request.Id), items), ct);
    return result.ToCreated("/Shipments", id => id.Value);
  }
}

public class CreateShipmentRequest
{
  /// <summary>The order's id</summary>
  public int Id { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];
}

public class CreateShipmentValidator : Validator<CreateShipmentRequest>
{
  public CreateShipmentValidator()
  {
    RuleForEach(x => x.Items).SetValidator(new BookQuantityValidator());
  }
}
