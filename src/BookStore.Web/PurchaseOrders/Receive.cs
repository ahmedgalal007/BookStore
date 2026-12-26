using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Staff;
using BookStore.Web.Orders;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.PurchaseOrders;

public class Receive(IMediator mediator)
  : Endpoint<ReceivePurchaseOrderRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/PurchaseOrders/{Id:int:min(1)}/Deliveries");
    Permissions(StaffPermissions.StockAdjust);
    Tags("PurchaseOrders");
    Summary(s =>
    {
      s.Summary = "Receive a delivery";
      s.Description = "Adds the copies that arrived to the warehouse. The rest of the order can arrive later.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(ReceivePurchaseOrderRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new ReceivePurchaseOrderCommand(PurchaseOrderId.From(request.Id), request.GetItems(),
      request.Note), ct);
    return result.ToNoContent();
  }
}

public class ReceivePurchaseOrderRequest
{
  public int Id { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];

  /// <summary>Such as the number of the delivery note</summary>
  public string? Note { get; set; }

  public IReadOnlyList<BookQuantity> GetItems() =>
    Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
}

public class ReceivePurchaseOrderValidator : Validator<ReceivePurchaseOrderRequest>
{
  public ReceivePurchaseOrderValidator()
  {
    RuleFor(x => x.Items).NotEmpty();
    RuleForEach(x => x.Items).SetValidator(new BookQuantityValidator());
    RuleFor(x => x.Note).MaximumLength(StockMovement.NoteMaxLength);
  }
}
