using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.Invoices;

/// <summary>Records money given back to the customer, in the invoice's currency.</summary>
public record RefundPaymentCommand(InvoiceId InvoiceId, decimal Amount, PaymentMethod Method, string? Reference)
  : ICommand<Result>;

public class RefundPaymentHandler(IRepository<Invoice> invoices, TimeProvider clock)
  : ICommandHandler<RefundPaymentCommand, Result>
{
  public async ValueTask<Result> Handle(RefundPaymentCommand command, CancellationToken ct)
  {
    var invoice = await invoices.GetByIdAsync(command.InvoiceId, ct);
    if (invoice is null) return Result.NotFound();

    var result = invoice.Refund(command.Amount, command.Method, command.Reference, clock.GetUtcNow().UtcDateTime);
    if (result.IsSuccess) await invoices.SaveChangesAsync(ct);
    return result;
  }
}
