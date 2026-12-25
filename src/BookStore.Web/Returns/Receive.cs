using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Returns;

public class Receive(IMediator mediator)
  : Endpoint<ReceiveReturnRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/Receive");
    Permissions(StaffPermissions.ShipmentsManage);
    Tags("Returns");
    Summary(s =>
    {
      s.Summary = "Receive a return";
      s.Description = "Puts the good copies in the stock and credits the good and the damaged ones on the invoice. "
        + "Leave out copies that didn't come back or aren't accepted.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ReceiveReturnRequest request, CancellationToken ct)
  {
    var received = request.Items
      .Select(item => new ReceivedCopies(BookId.From(item.BookId), item.Restocked, item.Damaged)).ToList();
    var result = await mediator.Send(new ReceiveReturnCommand(CustomerReturnId.From(request.Id), received), ct);
    return result.ToNoContent();
  }
}

public class ReceiveReturnRequest
{
  public int Id { get; set; }
  public List<ReceivedCopiesRequest> Items { get; set; } = [];
}

public class ReceivedCopiesRequest
{
  public int BookId { get; set; }

  /// <summary>Copies that can be sold again</summary>
  public int Restocked { get; set; }

  /// <summary>Copies that can't be sold again, but are credited</summary>
  public int Damaged { get; set; }
}

public class ReceiveReturnValidator : Validator<ReceiveReturnRequest>
{
  public ReceiveReturnValidator()
  {
    RuleFor(x => x.Items).NotEmpty();
    RuleForEach(x => x.Items).ChildRules(item =>
    {
      item.RuleFor(x => x.BookId).GreaterThan(0);
      item.RuleFor(x => x.Restocked).InclusiveBetween(0, ValidationRules.MaxQuantity);
      item.RuleFor(x => x.Damaged).InclusiveBetween(0, ValidationRules.MaxQuantity);
    });
  }
}
