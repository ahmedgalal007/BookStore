using BookStore.Core.BookAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class SetLowStockLevel(IMediator mediator)
  : Endpoint<SetLowStockLevelRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Books/{Id:int:min(1)}/LowStockLevel");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Set when a book is low";
      s.Description = "The book is low when no more copies than the level can be sold. Send null to stop watching it.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SetLowStockLevelRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SetLowStockLevelCommand(BookId.From(request.Id), request.Level), ct);
    return result.ToNoContent();
  }
}

public class SetLowStockLevelRequest
{
  public int Id { get; set; }
  public int? Level { get; set; }
}

public class SetLowStockLevelValidator : Validator<SetLowStockLevelRequest>
{
  public SetLowStockLevelValidator()
  {
    RuleFor(x => x.Level).InclusiveBetween(0, ValidationRules.MaxQuantity);
  }
}
