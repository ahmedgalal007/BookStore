using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Returns;

/// <summary>Agrees that a customer sends delivered books back. Nothing is credited until they arrive.</summary>
public record OpenReturnCommand(OrderId OrderId, IReadOnlyList<BookQuantity> Items, ReturnReason Reason, string? Notes)
  : ICommand<Result<CustomerReturnId>>;

public class OpenReturnHandler(
  IReadRepository<Order> orders,
  IReadRepository<Invoice> invoices,
  IRepository<CustomerReturn> returns,
  TimeProvider clock) : ICommandHandler<OpenReturnCommand, Result<CustomerReturnId>>
{
  public async ValueTask<Result<CustomerReturnId>> Handle(OpenReturnCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null) return Result.NotFound();

    var putAside = order.PutInReturn(command.Items);
    if (!putAside.IsSuccess) return putAside;

    var invoice = await invoices.SingleOrDefaultAsync(new InvoiceByOrderSpec(order.Id), ct)
      ?? throw new InvalidOperationException($"Delivered order {order.Id.Value} has no invoice.");

    // Saves the order and the return together: the repositories share one database context.
    var customerReturn = await returns.AddAsync(
      new CustomerReturn(invoice, command.Items, command.Reason, command.Notes, clock.GetUtcNow().UtcDateTime), ct);
    return customerReturn.Id;
  }
}
