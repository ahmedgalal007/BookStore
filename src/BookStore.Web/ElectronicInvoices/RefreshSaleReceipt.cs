using BookStore.UseCases;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class RefreshSaleReceipt(IMediator mediator)
  : Endpoint<RefreshSaleReceiptRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/ElectronicReceipt/Refresh");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Ask the tax authority about the e-receipt of a sale";
      s.Description = "The API also does this by itself every minute while the receipt is being checked.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(RefreshSaleReceiptRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RefreshReceiptCommand(DocumentNumber.ForInvoice(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class RefreshSaleReceiptRequest
{
  public int Id { get; set; }
}
