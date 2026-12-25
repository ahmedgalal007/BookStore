using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class SendReturnReceipt(IMediator mediator)
  : Endpoint<SendReturnReceiptRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/ElectronicReceipt");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Send the e-receipt of a return";
      s.Description = "The tax authority must have accepted the receipt of the sale. The API also does this by itself soon after the books come back.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SendReturnReceiptRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SendReturnReceiptCommand(CustomerReturnId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class SendReturnReceiptRequest
{
  public int Id { get; set; }
}
