using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class SendCreditNote(IMediator mediator)
  : Endpoint<SendElectronicCreditNoteRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/ElectronicCreditNote");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Send a return's credit note to the tax authority";
      s.Description = "The return must be received, and the tax authority must have accepted its invoice.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(SendElectronicCreditNoteRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new SendElectronicCreditNoteCommand(CustomerReturnId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class SendElectronicCreditNoteRequest
{
  public int Id { get; set; }
}
