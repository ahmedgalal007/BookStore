using BookStore.Core;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Orders;

namespace BookStore.UseCases.Shop;

/// <summary>
/// A customer orders the books in their cart. The order waits as Pending until staff confirm it, like the orders
/// that staff enter. The phone and address are remembered for the customer's next order.
/// </summary>
/// <param name="CustomerId">The signed-in customer.</param>
/// <param name="CheckoutId">Sending the same checkout again returns the first order.</param>
/// <param name="Currency">The currency to pay in.</param>
/// <param name="Phone">For the delivery.</param>
/// <param name="ShippingAddress">Where the books go.</param>
/// <param name="Notes">Free text.</param>
/// <param name="ExpectedTotal">The total that the customer saw and agreed to.</param>
/// <param name="Items">The books, each once.</param>
public record PlaceOrderCommand(
  CustomerId CustomerId,
  Guid CheckoutId,
  Currency Currency,
  string Phone,
  string ShippingAddress,
  string? Notes,
  decimal ExpectedTotal,
  IReadOnlyList<BookQuantity> Items) : ICommand<Result<OrderId>>;

public class PlaceOrderHandler(
  IMediator mediator,
  IOrderQueryService orders,
  IReadRepository<Customer> customers) : ICommandHandler<PlaceOrderCommand, Result<OrderId>>
{
  public async ValueTask<Result<OrderId>> Handle(PlaceOrderCommand command, CancellationToken ct)
  {
    if (await orders.FindByCheckoutAsync(command.CustomerId, command.CheckoutId, ct) is { } placed) return placed;

    var customer = await customers.GetByIdAsync(command.CustomerId, ct);
    if (customer is null) return BusinessRule.Broken("customer.not_found", "The customer doesn't exist.");

    var quote = await mediator.Send(new GetQuoteQuery(command.CustomerId, command.Currency, command.Items), ct);
    if (!quote.IsSuccess) return Result.Invalid(quote.ValidationErrors);

    if (quote.Value.Lines.FirstOrDefault(line => line.Problem is not null) is { } line)
    {
      return BusinessRule.Broken(line.Problem!, $"Book {line.BookId} can't be ordered.");
    }

    if (quote.Value.Total != command.ExpectedTotal)
    {
      return BusinessRule.Broken("order.price_changed", $"The total is now {quote.Value.Total}.");
    }

    // Saved together with the order, because the repositories share one database context.
    customer.UpdateContact(customer.Name, command.Phone, command.ShippingAddress);

    return await mediator.Send(new CreateOrderCommand(command.CustomerId, command.Currency, quote.Value.ShippingFee,
      command.ShippingAddress, quote.Value.DiscountPercent, command.Notes, command.Items, command.CheckoutId), ct);
  }
}
