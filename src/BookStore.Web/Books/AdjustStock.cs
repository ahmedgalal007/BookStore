using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class AdjustStock(IMediator mediator)
  : Endpoint<AdjustStockRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Books/{Id:int:min(1)}/StockAdjustments");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "Add or remove copies";
      s.Description = "A positive change adds copies to the stock and a negative one removes them.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(AdjustStockRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new AdjustStockCommand(BookId.From(request.Id), request.Change), ct);
    return result.ToNoContent();
  }
}

public class AdjustStockRequest
{
  public int Id { get; set; }
  public int Change { get; set; }
}

public class AdjustStockValidator : Validator<AdjustStockRequest>
{
  public AdjustStockValidator()
  {
    RuleFor(x => x.Change)
      .NotEqual(0)
      .InclusiveBetween(-ValidationRules.MaxQuantity, ValidationRules.MaxQuantity);
  }
}
