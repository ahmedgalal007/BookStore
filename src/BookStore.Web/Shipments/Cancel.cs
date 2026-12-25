using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shipments;

public class Cancel(IMediator mediator)
  : Endpoint<CancelShipmentRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shipments/{Id:int:min(1)}/Cancel");
    Permissions(StaffPermissions.ShipmentsManage);
    Tags("Shipments");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Cancel a shipment";
      s.Description = "Only before it leaves. Its copies stay reserved for the order.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelShipmentRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CancelShipmentCommand(ShipmentId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class CancelShipmentRequest
{
  public int Id { get; set; }
}
