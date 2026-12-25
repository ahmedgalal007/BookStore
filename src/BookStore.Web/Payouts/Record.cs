using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Payouts;

public class Record(IMediator mediator)
  : Endpoint<RecordPayoutRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Publishers/{Id:int:min(1)}/Payouts");
    Permissions(StaffPermissions.PayoutsManage);
    Tags("Payouts");
    Summary(s =>
    {
      s.Summary = "Record a payout";
      s.Description = "Money already paid to the publisher, in EGP. It can't be more than what is owed.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(RecordPayoutRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RecordPayoutCommand(PublisherId.From(request.Id), request.Amount,
      PaymentMethod.FromName(request.Method), request.Reference, request.PaidOn), ct);
    return result.ToCreated("/Payouts", id => id.Value);
  }
}

public class RecordPayoutRequest
{
  public int Id { get; set; }
  public decimal Amount { get; set; }

  /// <summary>Cash, BankTransfer, Card, Cheque or MobileWallet</summary>
  public string Method { get; set; } = PaymentMethod.BankTransfer.Name;
  public string? Reference { get; set; }
  public DateOnly PaidOn { get; set; }
}

public class RecordPayoutValidator : Validator<RecordPayoutRequest>
{
  public RecordPayoutValidator()
  {
    RuleFor(x => x.Amount).GreaterThan(0);
    RuleFor(x => x.Method).NotEmpty().NameOf<RecordPayoutRequest, PaymentMethod>();
    RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength);
    RuleFor(x => x.PaidOn).GreaterThan(new DateOnly(2000, 1, 1));
  }
}
