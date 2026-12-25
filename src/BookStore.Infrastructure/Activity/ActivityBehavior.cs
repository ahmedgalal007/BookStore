using Ardalis.Result;
using BookStore.Infrastructure.Data;
using BookStore.UseCases.Activity;
using Mediator;

namespace BookStore.Infrastructure.Activity;

/// <summary>Has the commands of staff recorded in the activity log. See <see cref="StaffAction"/>.</summary>
public class ActivityBehavior<TMessage, TResponse>(ICurrentStaff currentStaff, ActivityRecorder recorder,
  AppDbContext db) : IPipelineBehavior<TMessage, TResponse>
  where TMessage : notnull, IMessage
{
  public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next,
    CancellationToken cancellationToken)
  {
    if (StaffAction.Find(message) is not { } action || currentStaff.Find() is not { } person)
    {
      return await next(message, cancellationToken);
    }

    recorder.Start(action, message, person);
    try
    {
      if (action.GetCreatedId is null) return await next(message, cancellationToken);

      // The entry needs the new ID, so it is saved after it, in the same transaction.
      await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
      var response = await next(message, cancellationToken);
      if (response is not Ardalis.Result.IResult { Status: ResultStatus.Ok } result) return response;

      await recorder.SaveCreatedAsync(db, action.GetCreatedId(result.GetValue()), cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      return response;
    }
    finally
    {
      recorder.Stop();
    }
  }
}
