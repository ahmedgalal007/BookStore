using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.UseCases.Shop;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class GetBook(IMediator mediator)
  : Endpoint<GetShopBookRequest,
             Results<Ok<ShopBookDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Get("/Shop/Books/{Id:int:min(1)}");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Get a book that is for sale";
      s.Description = "No account is needed.";
    });
  }

  public override async Task<Results<Ok<ShopBookDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetShopBookRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new GetShopBookQuery(BookId.From(request.Id), Currency.FromName(request.Currency)), ct);
    return result.ToOk();
  }
}

public class GetShopBookRequest
{
  public int Id { get; set; }

  /// <summary>The price is converted to this currency</summary>
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;
}

public class GetShopBookValidator : Validator<GetShopBookRequest>
{
  public GetShopBookValidator()
  {
    RuleFor(x => x.Currency).NotEmpty().NameOf<GetShopBookRequest, Currency>();
  }
}
