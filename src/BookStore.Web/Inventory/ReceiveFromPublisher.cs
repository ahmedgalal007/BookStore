using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ReceiveFromPublisher(IMediator mediator)
  : Endpoint<ReceiveFromPublisherRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Publishers/{Id:int:min(1)}/Deliveries");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Receive books from a publisher";
      s.Description = "Adds the copies to the warehouse and takes them off the publisher's own stock, if that is known.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ReceiveFromPublisherRequest request, CancellationToken ct)
  {
    var command = new ReceiveFromPublisherCommand(PublisherId.From(request.Id), request.GetItems(), request.Note);
    var result = await mediator.Send(command, ct);
    return result.ToNoContent();
  }
}

public class ReceiveFromPublisherRequest : PublisherStockRequest;

public class ReceiveFromPublisherValidator() : PublisherStockValidator<ReceiveFromPublisherRequest>(minQuantity: 1);
