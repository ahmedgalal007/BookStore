using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Shop;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class ListBooks(IMediator mediator)
  : Endpoint<ListShopBooksRequest,
             Results<Ok<UseCases.PagedResult<ShopBookDto>>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Books");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "List the books that are for sale";
      s.Description = "Search looks in the title, author and ISBN. No account is needed.";
    });
  }

  public override async Task<Results<Ok<UseCases.PagedResult<ShopBookDto>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(ListShopBooksRequest request, CancellationToken ct)
  {
    PublisherId? publisherId = request.PublisherId is { } publisher ? PublisherId.From(publisher) : null;
    BookSeriesId? seriesId = request.SeriesId is { } series ? BookSeriesId.From(series) : null;
    CategoryId? categoryId = request.CategoryId is { } category ? CategoryId.From(category) : null;
    var filter = new BookFilter(request.Search, publisherId, true, seriesId, categoryId);
    var result = await mediator.Send(
      new ListShopBooksQuery(filter, Currency.FromName(request.Currency), request.Page, request.PerPage), ct);
    return result.ToOk();
  }
}

public class ListShopBooksRequest : PagedRequest
{
  public string? Search { get; set; }
  public int? PublisherId { get; set; }
  public int? SeriesId { get; set; }

  /// <summary>Also finds the books whose series is in the category</summary>
  public int? CategoryId { get; set; }

  /// <summary>Prices are converted to this currency</summary>
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;
}

public class ListShopBooksValidator : PagedRequestValidator<ListShopBooksRequest>
{
  public ListShopBooksValidator()
  {
    RuleFor(x => x.Search).MaximumLength(100);
    RuleFor(x => x.PublisherId).GreaterThan(0);
    RuleFor(x => x.SeriesId).GreaterThan(0);
    RuleFor(x => x.CategoryId).GreaterThan(0);
    RuleFor(x => x.Currency).NotEmpty().NameOf<ListShopBooksRequest, Currency>();
  }
}
