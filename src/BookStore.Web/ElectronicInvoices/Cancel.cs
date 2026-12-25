using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.ElectronicInvoices;

public class Cancel(IMediator mediator)
  : Endpoint<CancelElectronicInvoiceRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Invoices/{Id:int:min(1)}/ElectronicInvoice/Cancel");
    Permissions(StaffPermissions.TaxManage);
    Tags("ElectronicInvoices");
    Summary(s =>
    {
      s.Summary = "Cancel an e-invoice at the tax authority";
      s.Description = "Possible only for some days after it was sent. The buyer sees the reason.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancelElectronicInvoiceRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new CancelElectronicInvoiceCommand(InvoiceId.From(request.Id), request.Reason), ct);
    return result.ToNoContent();
  }
}

public class CancelElectronicInvoiceRequest
{
  public int Id { get; set; }
  public string Reason { get; set; } = string.Empty;
}

public class CancelElectronicInvoiceValidator : Validator<CancelElectronicInvoiceRequest>
{
  public CancelElectronicInvoiceValidator()
  {
    RuleFor(x => x.Reason).NotEmpty().MaximumLength(ElectronicDocument.ReasonMaxLength);
  }
}
