using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class RemoveCover(IMediator mediator)
  : Endpoint<RemoveBookCoverRequest,
             Results<NoContent, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Delete("/Books/{Id:int:min(1)}/Cover");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "Remove a book's main picture";
      s.Description = "The storefront then shows the title in its place.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ProblemHttpResult>>
    ExecuteAsync(RemoveBookCoverRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new RemoveBookCoverCommand(BookId.From(request.Id)), ct);
    return result.ToNoContent();
  }
}

public class RemoveBookCoverRequest
{
  public int Id { get; set; }
}
