using BookStore.Core.PayoutAggregate;

namespace BookStore.UseCases.Payouts;

/// <summary>Takes back a payout that was recorded by mistake, so its amount is owed again.</summary>
public record CancelPayoutCommand(PayoutId PayoutId) : ICommand<Result>;

public class CancelPayoutHandler(IRepository<Payout> payouts, TimeProvider clock)
  : ICommandHandler<CancelPayoutCommand, Result>
{
  public async ValueTask<Result> Handle(CancelPayoutCommand command, CancellationToken ct)
  {
    var payout = await payouts.GetByIdAsync(command.PayoutId, ct);
    if (payout is null) return Result.NotFound();

    var result = payout.Cancel(clock.GetUtcNow().UtcDateTime);
    if (result.IsSuccess) await payouts.SaveChangesAsync(ct);
    return result;
  }
}
