using BookStore.Core.BookAggregate;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Inventory;

public class AdjustStock(IMediator mediator)
  : Endpoint<AdjustStockRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Books/{Id:int:min(1)}/StockAdjustments");
    Permissions(StaffPermissions.StockAdjust);
    Tags("Inventory");
    Summary(s =>
    {
      s.Summary = "Add or remove copies";
      s.Description = "A positive change adds copies to the warehouse and a negative one removes them.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(AdjustStockRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new AdjustStockCommand(BookId.From(request.Id), request.Change,
      ValidationRules.Parse<StockReason>(request.Reason) ?? StockReason.Correction, request.Note), ct);
    return result.ToNoContent();
  }
}

public class AdjustStockRequest
{
  public int Id { get; set; }
  public int Change { get; set; }

  /// <summary>Damaged, Lost or Correction. Correction when left out</summary>
  public string? Reason { get; set; }
  public string? Note { get; set; }
}

public class AdjustStockValidator : Validator<AdjustStockRequest>
{
  public AdjustStockValidator()
  {
    RuleFor(x => x.Change)
      .NotEqual(0)
      .InclusiveBetween(-ValidationRules.MaxQuantity, ValidationRules.MaxQuantity);
    RuleFor(x => x.Change).LessThan(0)
      .When(x => x.Reason == StockReason.Damaged.Name || x.Reason == StockReason.Lost.Name);
    RuleFor(x => x.Reason)
      .Must(name => string.IsNullOrEmpty(name) || StockReason.ForAdjustments.Any(reason => reason.Name == name))
      .WithMessage($"Must be one of: {string.Join(", ", StockReason.ForAdjustments.Select(reason => reason.Name))}");
    RuleFor(x => x.Note).MaximumLength(StockMovement.NoteMaxLength);
  }
}
