using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class Update(IMediator mediator)
  : Endpoint<UpdatePublisherRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Publishers/{Id:int:min(1)}");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "Rename a publisher";
      s.Description = "Existing orders and invoices are not affected.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdatePublisherRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RenamePublisherCommand(PublisherId.From(request.Id), request.Name), ct);
    return result.ToNoContent();
  }
}

public class UpdatePublisherRequest
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;
}

public class UpdatePublisherValidator : Validator<UpdatePublisherRequest>
{
  public UpdatePublisherValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Publisher.NameMaxLength);
  }
}
