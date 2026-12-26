using BookStore.Core.BookAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class CountStock(IMediator mediator)
  : Endpoint<CountStockRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Books/{Id:int:min(1)}/StockCounts");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Record a count of the warehouse";
      s.Description = "Sets the stock to the copies that were counted, minus those that confirmed orders wait for.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CountStockRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CountStockCommand(BookId.From(request.Id), request.Counted, request.Expected,
      request.Note), ct);
    return result.ToNoContent();
  }
}

public class CountStockRequest
{
  public int Id { get; set; }

  /// <summary>All copies on the shelf, those of confirmed orders too</summary>
  public int Counted { get; set; }

  /// <summary>The onHand of the inventory when the count started</summary>
  public int Expected { get; set; }
  public string? Note { get; set; }
}

public class CountStockValidator : Validator<CountStockRequest>
{
  public CountStockValidator()
  {
    RuleFor(x => x.Counted).InclusiveBetween(0, ValidationRules.MaxQuantity);
    RuleFor(x => x.Expected).GreaterThanOrEqualTo(0);
    RuleFor(x => x.Note).MaximumLength(StockMovement.NoteMaxLength);
  }
}
