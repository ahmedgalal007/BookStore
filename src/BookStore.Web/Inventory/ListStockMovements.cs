using BookStore.Core.BookAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class ListStockMovements(IMediator mediator)
  : Endpoint<ListStockMovementsRequest,
             Results<Ok<UseCases.PagedResult<StockMovementDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Inventory/Movements");
    Permissions(StaffPermissions.StoreView);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "List stock movements";
      s.Description = "Newest first: every change to the copies in the warehouse and at the publishers.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<StockMovementDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListStockMovementsRequest request, CancellationToken ct)
  {
    BookId? bookId = request.BookId is { } book ? BookId.From(book) : null;
    PublisherId? publisherId = request.PublisherId is { } publisher ? PublisherId.From(publisher) : null;
    var filter = new StockMovementFilter(bookId, publisherId, ValidationRules.Parse<StockPlace>(request.Place),
      ValidationRules.Parse<StockReason>(request.Reason));
    var result = await mediator.Send(new ListStockMovementsQuery(filter, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListStockMovementsRequest : PagedRequest
{
  public int? BookId { get; set; }
  public int? PublisherId { get; set; }

  /// <summary>Warehouse or Publisher</summary>
  public string? Place { get; set; }

  /// <summary>Such as OrderConfirmed or ReceivedFromPublisher</summary>
  public string? Reason { get; set; }
}

public class ListStockMovementsValidator : PagedRequestValidator<ListStockMovementsRequest>
{
  public ListStockMovementsValidator()
  {
    RuleFor(x => x.BookId).GreaterThan(0);
    RuleFor(x => x.PublisherId).GreaterThan(0);
    RuleFor(x => x.Place).NameOf<ListStockMovementsRequest, StockPlace>();
    RuleFor(x => x.Reason).NameOf<ListStockMovementsRequest, StockReason>();
  }
}
