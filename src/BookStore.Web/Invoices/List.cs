using BookStore.Core.CustomerAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Invoices;

public class List(IMediator mediator)
  : Endpoint<ListInvoicesRequest,
             Results<Ok<UseCases.PagedResult<InvoiceSummaryDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Invoices");
    Permissions(StaffPermissions.InvoicesView);
    Tags("Invoices");
    Summary(s =>
    {
      s.Summary = "List invoices";
      s.Description = "Newest first. Filter by status or customer, or list only those with money to pay back.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<InvoiceSummaryDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListInvoicesRequest request, CancellationToken ct)
  {
    CustomerId? customerId = request.CustomerId is { } id ? CustomerId.From(id) : null;
    var result = await mediator.Send(new ListInvoicesQuery(
      ValidationRules.Parse<InvoiceStatus>(request.Status), customerId, request.OnlyRefundDue,
      request.OnlyReceiptProblems, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListInvoicesRequest : PagedRequest
{
  /// <summary>Unpaid, PartiallyPaid, Paid or Void</summary>
  public string? Status { get; set; }
  public int? CustomerId { get; set; }

  /// <summary>Only invoices whose customer must get money back</summary>
  [BindFrom("only_refund_due")]
  public bool OnlyRefundDue { get; set; }

  /// <summary>Only sales whose e-receipt is missing or was not accepted</summary>
  [BindFrom("only_receipt_problems")]
  public bool OnlyReceiptProblems { get; set; }
}

public class ListInvoicesValidator : PagedRequestValidator<ListInvoicesRequest>
{
  public ListInvoicesValidator()
  {
    RuleFor(x => x.Status).NameOf<ListInvoicesRequest, InvoiceStatus>();
    RuleFor(x => x.CustomerId).GreaterThan(0);
  }
}
