using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Orders;

public class Create(IMediator mediator)
  : Endpoint<CreateOrderRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Orders");
    Permissions(StaffPermissions.OrdersManage);
    Tags("Orders");
    Summary(s =>
    {
      s.Summary = "Create an order";
      s.Description = "The order starts as Pending. Prices are copied from the books and converted to the order's currency.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateOrderRequest request, CancellationToken ct)
  {
    var items = request.Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
    var result = await mediator.Send(new CreateOrderCommand(
      CustomerId.From(request.CustomerId),
      Currency.FromName(request.Currency),
      request.ShippingFee,
      request.ShippingAddress,
      request.DiscountPercent,
      request.Notes,
      items), ct);
    return result.ToCreated("/Orders", id => id.Value);
  }
}

public class CreateOrderRequest
{
  public int CustomerId { get; set; }
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;

  /// <summary>In the order's currency</summary>
  public decimal ShippingFee { get; set; }

  /// <summary>Leave empty to use the customer's address</summary>
  public string? ShippingAddress { get; set; }

  /// <summary>Leave empty to use the customer's discount</summary>
  public decimal? DiscountPercent { get; set; }
  public string? Notes { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];
}

public class CreateOrderValidator : Validator<CreateOrderRequest>
{
  public CreateOrderValidator()
  {
    RuleFor(x => x.CustomerId).GreaterThan(0);
    RuleFor(x => x.Currency).NotEmpty().NameOf<CreateOrderRequest, Currency>();
    RuleFor(x => x.ShippingFee).InclusiveBetween(0, ValidationRules.MaxAmount);
    RuleFor(x => x.ShippingAddress).MaximumLength(Customer.AddressMaxLength);
    RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100).PrecisionScale(5, 2, true);
    RuleFor(x => x.Notes).MaximumLength(Core.OrderAggregate.Order.NotesMaxLength);
    RuleFor(x => x.Items).NotEmpty();
    RuleForEach(x => x.Items).SetValidator(new BookQuantityValidator());
  }
}
