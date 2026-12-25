using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class Send(IMediator mediator)
  : Endpoint<SendElectronicInvoiceRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/ElectronicInvoice");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Send an invoice to the tax authority";
      s.Description = "Signs it first. The tax authority checks it afterwards, so its status changes a little later.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SendElectronicInvoiceRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SendElectronicInvoiceCommand(InvoiceId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class SendElectronicInvoiceRequest
{
  public int Id { get; set; }
}
