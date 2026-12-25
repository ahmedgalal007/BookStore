using BookStore.Core.CustomerReturnAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class RefreshCreditNote(IMediator mediator)
  : Endpoint<RefreshElectronicCreditNoteRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/ElectronicCreditNote/Refresh");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Description(builder => builder.ClearDefaultAccepts());
    Summary(s =>
    {
      s.Summary = "Ask the tax authority about a credit note";
      s.Description = "The API also does this by itself every minute for credit notes that are still being checked.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(RefreshElectronicCreditNoteRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RefreshElectronicCreditNoteCommand(CustomerReturnId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class RefreshElectronicCreditNoteRequest
{
  public int Id { get; set; }
}
