using BookStore.Core.InvoiceAggregate;

namespace BookStore.UseCases.Invoices;

/// <summary>Records money received for an invoice, in the invoice's currency.</summary>
public record RecordPaymentCommand(InvoiceId InvoiceId, decimal Amount, PaymentMethod Method, string? Reference)
  : ICommand<Result>;

public class RecordPaymentHandler(IRepository<Invoice> invoices, TimeProvider clock)
  : ICommandHandler<RecordPaymentCommand, Result>
{
  public async ValueTask<Result> Handle(RecordPaymentCommand command, CancellationToken ct)
  {
    var invoice = await invoices.GetByIdAsync(command.InvoiceId, ct);
    if (invoice is null) return Result.NotFound();

    var result = invoice.RecordPayment(command.Amount, command.Method, command.Reference, clock.GetUtcNow().UtcDateTime);
    if (result.IsSuccess) await invoices.SaveChangesAsync(ct);
    return result;
  }
}
