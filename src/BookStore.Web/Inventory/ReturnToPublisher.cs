using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ReturnToPublisher(IMediator mediator)
  : Endpoint<ReturnToPublisherRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Publishers/{Id:int:min(1)}/BooksSentBack");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Send books back to a publisher";
      s.Description = "Takes the copies out of the warehouse and adds them to the publisher's own stock, if that is known.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ReturnToPublisherRequest request, CancellationToken ct)
  {
    var command = new ReturnToPublisherCommand(PublisherId.From(request.Id), request.GetItems(), request.Note);
    var result = await mediator.Send(command, ct);
    return result.ToNoContent();
  }
}

public class ReturnToPublisherRequest : PublisherStockRequest;

public class ReturnToPublisherValidator() : PublisherStockValidator<ReturnToPublisherRequest>(minQuantity: 1);
