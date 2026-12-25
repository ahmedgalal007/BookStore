using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Tax;

namespace BookStore.UseCases.Orders;

/// <summary>
/// Accepts a pending order: takes its copies out of the stock, issues the invoice and adds the publishers' shares.
/// </summary>
public record ConfirmOrderCommand(OrderId OrderId) : ICommand<Result<InvoiceId>>;

public class ConfirmOrderHandler(
  IReadRepository<Order> orders,
  IReadRepository<Book> books,
  IReadRepository<Customer> customers,
  IReadRepository<TaxProfile> taxProfiles,
  IReadRepository<Publisher> publishers,
  IRepository<PublisherEarning> earnings,
  TimeProvider clock) : ICommandHandler<ConfirmOrderCommand, Result<InvoiceId>>
{
  public async ValueTask<Result<InvoiceId>> Handle(ConfirmOrderCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null) return Result.NotFound();

    var booksById = (await books.ListAsync(new BooksByIdsSpec(order.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id);

    var customer = await customers.GetByIdAsync(order.CustomerId, ct)
      ?? throw new InvalidOperationException($"Order {order.Id.Value} has no customer.");
    var taxProfile = await taxProfiles.GetOrDefaultAsync(ct);
    var taxed = order.ApplyVat(taxProfile.RulesFor(customer), booksById.Values);
    if (!taxed.IsSuccess) return taxed;

    var confirmed = order.Confirm();
    if (!confirmed.IsSuccess) return confirmed;

    foreach (var line in order.Lines)
    {
      var reserved = booksById[line.BookId].AdjustStock(-line.Quantity);
      if (!reserved.IsSuccess) return reserved;
    }

    var publishersById = (await publishers.ListAsync(
        new PublishersByIdsSpec(booksById.Values.Select(book => book.PublisherId)), ct))
      .ToDictionary(publisher => publisher.Id);
    var invoice = new Invoice(order, clock.GetUtcNow().UtcDateTime);
    var soldOn = BusinessCalendar.DayOf(invoice.IssuedAtUtc);

    // The repositories share one database context, so this saves the order, the stock, the invoice and the
    // publishers' shares together or not at all.
    await earnings.AddRangeAsync(invoice.Lines.Select(line =>
      new PublisherEarning(publishersById[booksById[line.BookId].PublisherId], invoice, line, soldOn)), ct);
    return invoice.Id;
  }
}
