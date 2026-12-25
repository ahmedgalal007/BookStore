using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.UseCases.Returns;

/// <summary>Drops a return whose books haven't come back. The customer can return them later.</summary>
public record CancelReturnCommand(CustomerReturnId ReturnId) : ICommand<Result>;

public class CancelReturnHandler(IRepository<CustomerReturn> returns, IReadRepository<Order> orders)
  : ICommandHandler<CancelReturnCommand, Result>
{
  public async ValueTask<Result> Handle(CancelReturnCommand command, CancellationToken ct)
  {
    var customerReturn = await returns.GetByIdAsync(command.ReturnId, ct);
    if (customerReturn is null) return Result.NotFound();

    var cancelled = customerReturn.Cancel();
    if (!cancelled.IsSuccess) return cancelled;

    var order = await orders.GetByIdAsync(customerReturn.OrderId, ct)
      ?? throw new InvalidOperationException($"Return {command.ReturnId.Value} has no order.");
    order.TakeOutOfReturn(customerReturn.GetItemsNotReceived());

    await returns.SaveChangesAsync(ct);
    return Result.Success();
  }
}
