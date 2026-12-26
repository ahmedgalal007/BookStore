using BookStore.Core.CategoryAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class CreateSeries(IMediator mediator)
  : Endpoint<CreateBookSeriesRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Series");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "Add a book series";
      s.Description = "A series belongs to one publisher.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateBookSeriesRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new CreateBookSeriesCommand(PublisherId.From(request.PublisherId), request.Name,
        [.. request.CategoryIds.Select(CategoryId.From)]), ct);
    return result.ToCreated("/Series", id => id.Value);
  }
}

public class CreateBookSeriesRequest
{
  public int PublisherId { get; set; }
  public string Name { get; set; } = string.Empty;

  /// <summary>All books of the series are in these categories too</summary>
  public IReadOnlyList<int> CategoryIds { get; set; } = [];
}

public class CreateBookSeriesValidator : Validator<CreateBookSeriesRequest>
{
  public CreateBookSeriesValidator()
  {
    RuleFor(x => x.PublisherId).GreaterThan(0);
    RuleFor(x => x.Name).NotEmpty().MaximumLength(BookSeries.NameMaxLength);
    RuleFor(x => x.CategoryIds).CategoryIds();
  }
}
