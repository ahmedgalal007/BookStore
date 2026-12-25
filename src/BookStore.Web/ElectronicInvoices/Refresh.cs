using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class Refresh(IMediator mediator)
  : Endpoint<RefreshElectronicInvoiceRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/ElectronicInvoice/Refresh");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Ask the tax authority about an e-invoice";
      s.Description = "The API also does this by itself every minute for invoices that are still being checked.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(RefreshElectronicInvoiceRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RefreshElectronicInvoiceCommand(InvoiceId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class RefreshElectronicInvoiceRequest
{
  public int Id { get; set; }
}
