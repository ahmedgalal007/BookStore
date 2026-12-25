using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class Create(IMediator mediator)
  : Endpoint<CreatePublisherRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Publishers");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "Add a publisher";
      s.Description = "Returns the new publisher's id.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreatePublisherRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new CreatePublisherCommand(request.Name), ct);
    return result.ToCreated("/Publishers", id => id.Value);
  }
}

public class CreatePublisherRequest
{
  public string Name { get; set; } = string.Empty;
}

public class CreatePublisherValidator : Validator<CreatePublisherRequest>
{
  public CreatePublisherValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(Publisher.NameMaxLength);
  }
}
