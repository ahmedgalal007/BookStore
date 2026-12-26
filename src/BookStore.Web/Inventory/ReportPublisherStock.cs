using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ReportPublisherStock(IMediator mediator)
  : Endpoint<ReportPublisherStockRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Publishers/{Id:int:min(1)}/Stock");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Record a publisher's own stock";
      s.Description = "Sets how many copies the publisher has of the books in the list. Its other books stay as they are.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ReportPublisherStockRequest request, CancellationToken ct)
  {
    var command = new ReportPublisherStockCommand(PublisherId.From(request.Id), request.GetItems(), request.Note);
    var result = await mediator.Send(command, ct);
    return result.ToNoContent();
  }
}

public class ReportPublisherStockRequest : PublisherStockRequest;

public class ReportPublisherStockValidator() : PublisherStockValidator<ReportPublisherStockRequest>(minQuantity: 0);
