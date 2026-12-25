using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Shop;
using BookStore.Web.Orders;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class PlaceOrder(IMediator mediator)
  : Endpoint<PlaceOrderRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Orders");
    AuthSchemes(CustomerSessionAuthentication.SchemeName);
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Order the books in a cart";
      s.Description = "The order waits for staff to confirm it. Sending the same checkoutId again returns the first order.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(PlaceOrderRequest request, CancellationToken ct)
  {
    var command = new PlaceOrderCommand(
      User.CustomerId,
      request.CheckoutId,
      Currency.FromName(request.Currency),
      request.Phone,
      request.ShippingAddress,
      request.Notes,
      request.ExpectedTotal,
      request.Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList());

    Result<OrderId> result;
    try
    {
      result = await mediator.Send(command, ct);
    }
    catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
    {
      // The same checkout was sent twice at once and the other one was saved first. Now it can be found.
      result = await mediator.Send(command, ct);
    }

    return result.ToCreated("/Shop/Orders", id => id.Value);
  }
}

public class PlaceOrderRequest
{
  /// <summary>Made up by the client, once for each checkout</summary>
  public Guid CheckoutId { get; set; }
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;
  public string Phone { get; set; } = string.Empty;
  public string ShippingAddress { get; set; } = string.Empty;
  public string? Notes { get; set; }

  /// <summary>The total of the quote that the customer agreed to</summary>
  public decimal ExpectedTotal { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];
}

public class PlaceOrderValidator : Validator<PlaceOrderRequest>
{
  public PlaceOrderValidator()
  {
    RuleFor(x => x.CheckoutId).NotEmpty();
    RuleFor(x => x.Currency).NotEmpty().NameOf<PlaceOrderRequest, Currency>();
    RuleFor(x => x.Phone).NotEmpty().MaximumLength(Customer.PhoneMaxLength);
    RuleFor(x => x.ShippingAddress).NotEmpty().MaximumLength(Customer.AddressMaxLength);
    RuleFor(x => x.Notes).MaximumLength(Core.OrderAggregate.Order.NotesMaxLength);
    RuleFor(x => x.Items).CartItems();
  }
}
