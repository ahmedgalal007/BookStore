using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class List(IMediator mediator)
  : Endpoint<ListBooksRequest,
             Results<Ok<UseCases.PagedResult<BookDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Books");
    Permissions(StaffPermissions.StoreView);
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "List books";
      s.Description = "Search looks in the title, author and ISBN.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<BookDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListBooksRequest request, CancellationToken ct)
  {
    PublisherId? publisherId = request.PublisherId is { } id ? PublisherId.From(id) : null;
    var filter = new BookFilter(request.Search, publisherId, request.OnlyActive);
    var result = await mediator.Send(new ListBooksQuery(filter, request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListBooksRequest : PagedRequest
{
  public string? Search { get; set; }
  public int? PublisherId { get; set; }

  /// <summary>Leave out books that are no longer sold</summary>
  [BindFrom("only_active")]
  public bool OnlyActive { get; set; }
}

public class ListBooksValidator : PagedRequestValidator<ListBooksRequest>
{
  public ListBooksValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
    RuleFor(x => x.PublisherId).GreaterThan(0);
  }
}
