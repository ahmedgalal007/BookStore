using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.UseCases.Orders;

/// <summary>
/// Cancels an order that has no shipments. If it was confirmed, its copies go back to the stock and its
/// invoice becomes void.
/// </summary>
public record CancelOrderCommand(OrderId OrderId) : ICommand<Result>;

public class CancelOrderHandler(
  IRepository<Order> orders,
  IReadRepository<Book> books,
  IReadRepository<Invoice> invoices,
  IReadRepository<ElectronicInvoice> electronicInvoices,
  ITaxAuthority taxAuthority) : ICommandHandler<CancelOrderCommand, Result>
{
  public async ValueTask<Result> Handle(CancelOrderCommand command, CancellationToken ct)
  {
    var order = await orders.GetByIdAsync(command.OrderId, ct);
    if (order is null) return Result.NotFound();

    var wasConfirmed = order.Status == OrderStatus.Confirmed;
    var cancelled = order.Cancel();
    if (!cancelled.IsSuccess) return cancelled;

    if (wasConfirmed)
    {
      var invoice = await invoices.SingleOrDefaultAsync(new InvoiceByOrderSpec(order.Id), ct)
        ?? throw new InvalidOperationException($"Confirmed order {order.Id.Value} has no invoice.");

      // A test document must not hold up real work once the company sends real ones.
      var isProduction = taxAuthority.Connection == TaxAuthorityConnection.Production;
      if ((await electronicInvoices.ListAsync(new ElectronicInvoicesByInvoiceSpec(invoice.Id), ct))
        .Any(document => document.Status.IsActive && (document.IsProduction || !isProduction)))
      {
        return BusinessRule.Broken("order.has_electronic_invoice",
          "Cancel the invoice at the tax authority first.");
      }

      var voided = invoice.Void();
      if (!voided.IsSuccess) return voided;

      var booksById = (await books.ListAsync(new BooksByIdsSpec(order.Lines.Select(l => l.BookId)), ct))
        .ToDictionary(book => book.Id);
      foreach (var line in order.Lines)
      {
        var returned = booksById[line.BookId].AdjustStock(line.Quantity);
        if (!returned.IsSuccess) return returned;
      }
    }

    // Saves the order, the stock and the invoice together, as in ConfirmOrderHandler.
    await orders.SaveChangesAsync(ct);
    return Result.Success();
  }
}
