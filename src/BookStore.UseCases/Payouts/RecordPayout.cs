using BookStore.Core;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Payouts;

/// <summary>Records money that was paid to a publisher, in EGP.</summary>
public record RecordPayoutCommand(PublisherId PublisherId, decimal Amount, PaymentMethod Method, string? Reference,
  DateOnly PaidOn) : ICommand<Result<PayoutId>>;

public class RecordPayoutHandler(
  IReadRepository<Publisher> publishers,
  IRepository<Payout> payouts,
  IPayoutQueryService queries,
  TimeProvider clock) : ICommandHandler<RecordPayoutCommand, Result<PayoutId>>
{
  public async ValueTask<Result<PayoutId>> Handle(RecordPayoutCommand command, CancellationToken ct)
  {
    // Loaded before the balance is read, so a payout recorded in between makes the save fail.
    var publisher = await publishers.GetByIdAsync(command.PublisherId, ct);
    if (publisher is null) return Result.NotFound();

    var now = clock.GetUtcNow().UtcDateTime;
    if (command.PaidOn > BusinessCalendar.DayOf(now))
    {
      return BusinessRule.Broken("payout.future_date", "The payment day is in the future.");
    }

    var balance = await queries.GetBalanceAsync(command.PublisherId, ct);
    var payout = Payout.Record(publisher, balance, command.Amount, command.Method, command.Reference, command.PaidOn, now);
    if (!payout.IsSuccess) return payout.Map(p => p.Id);

    // The repositories share one database context, so this saves the publisher too.
    await payouts.AddAsync(payout.Value, ct);
    return payout.Value.Id;
  }
}
