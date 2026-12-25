using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Tax;

namespace BookStore.UseCases.Orders;

/// <param name="CustomerId">The buyer.</param>
/// <param name="Currency">Book prices are converted to this currency.</param>
/// <param name="ShippingFee">In the order's currency.</param>
/// <param name="ShippingAddress">The customer's own address when empty.</param>
/// <param name="DiscountPercent">The customer's own discount when null.</param>
/// <param name="Notes">Free text.</param>
/// <param name="Items">The books, each once.</param>
/// <param name="CheckoutId">See <see cref="Order.CheckoutId"/>.</param>
public record CreateOrderCommand(
  CustomerId CustomerId,
  Currency Currency,
  decimal ShippingFee,
  string? ShippingAddress,
  decimal? DiscountPercent,
  string? Notes,
  IReadOnlyList<BookQuantity> Items,
  Guid? CheckoutId = null) : ICommand<Result<OrderId>>;

public class CreateOrderHandler(
  IRepository<Order> orders,
  IReadRepository<Customer> customers,
  IReadRepository<Book> books,
  IReadRepository<ExchangeRate> rates,
  IReadRepository<TaxProfile> taxProfiles,
  TimeProvider clock) : ICommandHandler<CreateOrderCommand, Result<OrderId>>
{
  public async ValueTask<Result<OrderId>> Handle(CreateOrderCommand command, CancellationToken ct)
  {
    var customer = await customers.GetByIdAsync(command.CustomerId, ct);
    if (customer is null) return BusinessRule.Broken("customer.not_found", "The customer doesn't exist.");

    var address = string.IsNullOrWhiteSpace(command.ShippingAddress) ? customer.Address : command.ShippingAddress;
    if (string.IsNullOrWhiteSpace(address))
    {
      return BusinessRule.Broken("order.no_address", "The order needs a shipping address.");
    }

    if (command.Items.Count == 0) return BusinessRule.Broken("order.empty", "The order has no books.");

    var converter = new CurrencyConverter(await rates.ListAsync(ct));
    var rate = converter.GetRateToBase(command.Currency);
    if (!rate.IsSuccess) return Result.Invalid(rate.ValidationErrors);

    var order = new Order(command.CustomerId, command.Currency, rate.Value,
      command.DiscountPercent ?? customer.DiscountPercent, command.ShippingFee, address, command.Notes,
      clock.GetUtcNow().UtcDateTime, command.CheckoutId);

    var booksById = (await books.ListAsync(new BooksByIdsSpec(command.Items.Select(i => i.BookId)), ct))
      .ToDictionary(book => book.Id);

    foreach (var item in command.Items)
    {
      if (!booksById.TryGetValue(item.BookId, out var book))
      {
        return BusinessRule.Broken("book.not_found", $"Book {item.BookId.Value} doesn't exist.");
      }

      var unitPrice = converter.Convert(book.Price, book.Currency, command.Currency);
      if (!unitPrice.IsSuccess) return Result.Invalid(unitPrice.ValidationErrors);

      var added = order.AddLine(book, unitPrice.Value, item.Quantity);
      if (!added.IsSuccess) return added;
    }

    var taxProfile = await taxProfiles.GetOrDefaultAsync(ct);
    var taxed = order.ApplyVat(taxProfile.RulesFor(customer), booksById.Values);
    if (!taxed.IsSuccess) return taxed;

    await orders.AddAsync(order, ct);
    return order.Id;
  }
}
