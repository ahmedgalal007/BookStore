using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shipments;

public class Deliver(IMediator mediator)
  : Endpoint<DeliverShipmentRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shipments/{Id:int:min(1)}/Deliver");
    Permissions(StaffPermissions.ShipmentsManage);
    Tags("Shipments");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Mark a shipment as delivered";
      s.Description = "The customer received the parcel.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(DeliverShipmentRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new DeliverShipmentCommand(ShipmentId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class DeliverShipmentRequest
{
  public int Id { get; set; }
}
