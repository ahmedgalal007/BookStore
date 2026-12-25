using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class SendSaleReceipt(IMediator mediator)
  : Endpoint<SendSaleReceiptRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/ElectronicReceipt");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Send the e-receipt of a sale to a person";
      s.Description = "The API also does this by itself soon after the order is delivered. A receipt that was not accepted can be sent again.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SendSaleReceiptRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SendSaleReceiptCommand(InvoiceId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class SendSaleReceiptRequest
{
  public int Id { get; set; }
}
