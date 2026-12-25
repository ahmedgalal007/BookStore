using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Staff;
using BookStore.Web.Orders;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Returns;

public class Open(IMediator mediator)
  : Endpoint<OpenReturnRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Orders/{Id:int:min(1)}/Returns");
    Permissions(StaffPermissions.OrdersManage);
    Tags("Returns");
    Summary(s =>
    {
      s.Summary = "Open a return";
      s.Description = "For delivered books. Nothing is credited until the books are received.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(OpenReturnRequest request, CancellationToken ct)
  {
    var items = request.Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
    var result = await mediator.Send(new OpenReturnCommand(OrderId.From(request.Id), items,
      ReturnReason.FromName(request.Reason), request.Notes), ct);
    return result.ToCreated("/Returns", id => id.Value);
  }
}

public class OpenReturnRequest
{
  /// <summary>The order's id</summary>
  public int Id { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];

  /// <summary>Unsold, Damaged, WrongBook, ChangedMind or Other</summary>
  public string Reason { get; set; } = "";
  public string? Notes { get; set; }
}

public class OpenReturnValidator : Validator<OpenReturnRequest>
{
  public OpenReturnValidator()
  {
    RuleFor(x => x.Items).NotEmpty();
    RuleForEach(x => x.Items).SetValidator(new BookQuantityValidator());
    RuleFor(x => x.Reason).NotEmpty().NameOf<OpenReturnRequest, ReturnReason>();
    RuleFor(x => x.Notes).MaximumLength(CustomerReturn.NotesMaxLength);
  }
}
