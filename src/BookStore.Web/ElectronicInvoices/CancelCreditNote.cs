using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class CancelCreditNote(IMediator mediator)
  : Endpoint<CancelElectronicCreditNoteRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Returns/{Id:int:min(1)}/ElectronicCreditNote/Cancel");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Summary(s =>
    {
      s.Summary = "Cancel a return's credit note at the tax authority";
      s.Description = "Possible only for some days after it was sent. The buyer sees the reason.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelElectronicCreditNoteRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new CancelElectronicCreditNoteCommand(CustomerReturnId.From(request.Id), request.Reason), ct);
    return result.ToNoContent();
  }
}

public class CancelElectronicCreditNoteRequest
{
  public int Id { get; set; }
  public string Reason { get; set; } = string.Empty;
}

public class CancelElectronicCreditNoteValidator : Validator<CancelElectronicCreditNoteRequest>
{
  public CancelElectronicCreditNoteValidator()
  {
    RuleFor(x => x.Reason).NotEmpty().MaximumLength(ElectronicDocument.ReasonMaxLength);
  }
}
