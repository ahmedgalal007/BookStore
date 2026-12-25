using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Invoices;

public class RecordPayment(IMediator mediator)
  : Endpoint<RecordPaymentRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/Payments");
    Permissions(StaffPermissions.PaymentsManage);
    Tags("Invoices");
    Summary(s =>
    {
      s.Summary = "Record a payment";
      s.Description = "The amount is in the invoice's currency and can't be more than what is owed.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(RecordPaymentRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RecordPaymentCommand(InvoiceId.From(request.Id), request.Amount,
      PaymentMethod.FromName(request.Method), request.Reference), ct);
    return result.ToNoContent();
  }
}

public class RecordPaymentRequest
{
  public int Id { get; set; }
  public decimal Amount { get; set; }

  /// <summary>Cash, BankTransfer, Card, Cheque or MobileWallet</summary>
  public string Method { get; set; } = PaymentMethod.Cash.Name;
  public string? Reference { get; set; }
}

public class RecordPaymentValidator : Validator<RecordPaymentRequest>
{
  public RecordPaymentValidator()
  {
    RuleFor(x => x.Amount).GreaterThan(0);
    RuleFor(x => x.Method).NotEmpty().NameOf<RecordPaymentRequest, PaymentMethod>();
    RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength);
  }
}
