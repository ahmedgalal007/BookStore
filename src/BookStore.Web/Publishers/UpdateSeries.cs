using BookStore.Core.CategoryAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Publishers;

public class UpdateSeries(IMediator mediator)
  : Endpoint<UpdateBookSeriesRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Put("/Series/{Id:int:min(1)}");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Publishers");
    Summary(s =>
    {
      s.Summary = "Change a book series";
      s.Description = "Replaces the name and the categories. The publisher stays the same.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateBookSeriesRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new UpdateBookSeriesCommand(BookSeriesId.From(request.Id), request.Name,
      [.. request.CategoryIds.Select(CategoryId.From)]), ct);
    return result.ToNoContent();
  }
}

public class UpdateBookSeriesRequest
{
  public int Id { get; set; }
  public string Name { get; set; } = string.Empty;

  /// <summary>All books of the series are in these categories too</summary>
  public IReadOnlyList<int> CategoryIds { get; set; } = [];
}

public class UpdateBookSeriesValidator : Validator<UpdateBookSeriesRequest>
{
  public UpdateBookSeriesValidator()
  {
    RuleFor(x => x.Name).NotEmpty().MaximumLength(BookSeries.NameMaxLength);
    RuleFor(x => x.CategoryIds).CategoryIds();
  }
}
