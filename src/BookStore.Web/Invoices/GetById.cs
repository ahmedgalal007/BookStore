using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Invoices;

public class GetById(IMediator mediator)
  : Endpoint<GetInvoiceRequest,
             Results<Ok<InvoiceDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Invoices/{Id:int:min(1)}");
    Permissions(StaffPermissions.InvoicesView);
    Tags("Invoices");
    Summary(s =>
    {
      s.Summary = "Get an invoice";
      s.Description = "With its books and payments.";
    });
  }

  public override async Task<Results<Ok<InvoiceDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetInvoiceRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetInvoiceQuery(InvoiceId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class GetInvoiceRequest
{
  public int Id { get; set; }
}
