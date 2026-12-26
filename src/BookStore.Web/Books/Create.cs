using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.UseCases.Books;
using BookStore.UseCases.Staff;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Books;

public class Create(IMediator mediator)
  : Endpoint<CreateBookRequest,
             Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Books");
    Permissions(StaffPermissions.CatalogManage);
    Tags("Books");
    Summary(s =>
    {
      s.Summary = "Add a book";
      s.Description = "The price is in EGP unless another currency is given.";
    });
  }

  public override async Task<Results<Created<CreatedResponse>, NotFound, ProblemHttpResult>>
    ExecuteAsync(CreateBookRequest request, CancellationToken ct)
  {
    BookSeriesId? seriesId = request.SeriesId is { } id ? BookSeriesId.From(id) : null;
    var result = await mediator.Send(new CreateBookCommand(
      request.Title,
      request.Author,
      request.Isbn,
      PublisherId.From(request.PublisherId),
      seriesId,
      request.NumberInSeries,
      request.Price,
      Currency.FromName(request.Currency),
      request.StockQuantity,
      request.IsVatable,
      request.ItemCode,
      request.Description,
      [.. request.CategoryIds.Select(CategoryId.From)]), ct);
    return result.ToCreated("/Books", bookId => bookId.Value);
  }
}

public class CreateBookRequest
{
  public string Title { get; set; } = string.Empty;
  public string? Author { get; set; }
  public string? Isbn { get; set; }
  public int PublisherId { get; set; }
  public int? SeriesId { get; set; }
  public int? NumberInSeries { get; set; }
  public decimal Price { get; set; }
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;
  public int StockQuantity { get; set; }

  /// <summary>False for books, which the law exempts. True for other goods, such as stationery</summary>
  public bool IsVatable { get; set; }

  /// <summary>The tax authority's code for it. Leave empty to use the company's code for books</summary>
  public string? ItemCode { get; set; }

  /// <summary>HTML for the book's page: paragraphs, h3 and h4, lists, quotes, links, bold, italic and underlined text. Everything else is removed</summary>
  public string? Description { get; set; }

  /// <summary>The categories it is in, beside those of its series</summary>
  public IReadOnlyList<int> CategoryIds { get; set; } = [];
}

public class CreateBookValidator : Validator<CreateBookRequest>
{
  public CreateBookValidator()
  {
    RuleFor(x => x.Title).NotEmpty().MaximumLength(Book.TitleMaxLength);
    RuleFor(x => x.Author).MaximumLength(Book.AuthorMaxLength);
    RuleFor(x => x.Isbn).MaximumLength(Book.IsbnMaxLength);
    RuleFor(x => x.PublisherId).GreaterThan(0);
    RuleFor(x => x.CategoryIds).CategoryIds();
    RuleFor(x => x.SeriesId).GreaterThan(0);
    RuleFor(x => x.NumberInSeries).GreaterThan(0);
    RuleFor(x => x.Price).InclusiveBetween(0, ValidationRules.MaxAmount);
    RuleFor(x => x.Currency).NotEmpty().NameOf<CreateBookRequest, Currency>();
    RuleFor(x => x.ItemCode).MaximumLength(Core.TaxAggregate.ItemCode.MaxLength);
    RuleFor(x => x.StockQuantity).InclusiveBetween(0, ValidationRules.MaxQuantity);
  }
}
