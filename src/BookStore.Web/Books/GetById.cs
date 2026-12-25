using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class GetById(IMediator mediator)
  : Endpoint<GetBookRequest,
             Results<Ok<BookDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Books/{Id:int:min(1)}");
    Permissions(StaffPermissions.StoreView);
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "Get a book";
      s.Description = "With its publisher, series, price and stock.";
    });
  }

  public override async Task<Results<Ok<BookDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetBookRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetBookQuery(BookId.From(request.Id)), ct);
    return result.ToOk();
  }
}

public class GetBookRequest
{
  public int Id { get; set; }
}
