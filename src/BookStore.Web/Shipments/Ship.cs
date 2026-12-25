using BookStore.Core.ShipmentAggregate;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shipments;

public class Ship(IMediator mediator)
  : Endpoint<ShipShipmentRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shipments/{Id:int:min(1)}/Ship");
    Permissions(StaffPermissions.ShipmentsManage);
    Tags("Shipments");
    Summary(s =>
    {
      s.Summary = "Mark a shipment as shipped";
      s.Description = "The parcel left with the carrier.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ShipShipmentRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new ShipShipmentCommand(ShipmentId.From(request.Id), request.Carrier, request.TrackingNumber), ct);
    return result.ToNoContent();
  }
}

public class ShipShipmentRequest
{
  public int Id { get; set; }
  public string Carrier { get; set; } = string.Empty;
  public string? TrackingNumber { get; set; }
}

public class ShipShipmentValidator : Validator<ShipShipmentRequest>
{
  public ShipShipmentValidator()
  {
    RuleFor(x => x.Carrier).NotEmpty().MaximumLength(Shipment.CarrierMaxLength);
    RuleFor(x => x.TrackingNumber).MaximumLength(Shipment.TrackingNumberMaxLength);
  }
}
