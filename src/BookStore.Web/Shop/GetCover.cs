using BookStore.Core.BookAggregate;
using BookStore.UseCases.Shop;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class GetCover(IMediator mediator)
  : Endpoint<GetShopCoverRequest,
             Results<FileContentHttpResult, NotFound>>
{
  public override void Configure()
  {
    Get("/Shop/Covers/{Id:guid}");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Get a book's picture";
      s.Description = "As WebP. A picture never changes: a book with a new picture has a new cover ID.";
    });
  }

  public override async Task<Results<FileContentHttpResult, NotFound>>
    ExecuteAsync(GetShopCoverRequest request, CancellationToken ct)
  {
    if (request.Id == Guid.Empty) return TypedResults.NotFound();

    var result = await mediator.Send(new GetShopCoverQuery(BookCoverId.From(request.Id), request.Small), ct);
    return result.IsSuccess ? TypedResults.Bytes(result.Value, BookCover.ContentType) : TypedResults.NotFound();
  }
}

public class GetShopCoverRequest
{
  public Guid Id { get; set; }

  /// <summary>The size for lists</summary>
  [QueryParam]
  public bool Small { get; set; }
}
