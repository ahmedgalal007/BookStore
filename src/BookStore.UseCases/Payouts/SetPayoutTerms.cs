using BookStore.Core.PublisherAggregate;

namespace BookStore.UseCases.Payouts;

/// <summary>Changes a publisher's share and payment day for later sales.</summary>
public record SetPayoutTermsCommand(PublisherId PublisherId, decimal SharePercent, ShareBasis ShareBasis, int PaymentDays)
  : ICommand<Result>;

public class SetPayoutTermsHandler(IRepository<Publisher> publishers) : ICommandHandler<SetPayoutTermsCommand, Result>
{
  public async ValueTask<Result> Handle(SetPayoutTermsCommand command, CancellationToken ct)
  {
    var publisher = await publishers.GetByIdAsync(command.PublisherId, ct);
    if (publisher is null) return Result.NotFound();

    publisher.SetPayoutTerms(command.SharePercent, command.ShareBasis, command.PaymentDays);
    await publishers.SaveChangesAsync(ct);
    return Result.Success();
  }
}
