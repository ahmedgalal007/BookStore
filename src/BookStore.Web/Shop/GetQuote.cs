using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.UseCases.Shop;
using BookStore.Web.Orders;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Web.Shop;

public class GetQuote(IMediator mediator)
  : Endpoint<QuoteRequest,
             Results<Ok<QuoteDto>, NotFound, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post("/Shop/Quote");
    AllowAnonymous();
    Tags("Shop");
    Summary(s =>
    {
      s.Summary = "Price a cart";
      s.Description = "Changes nothing. With the token of a signed-in customer, their discount is included.";
    });
  }

  public override async Task<Results<Ok<QuoteDto>, NotFound, ProblemHttpResult>>
    ExecuteAsync(QuoteRequest request, CancellationToken ct)
  {
    // The endpoint is open to visitors, so nothing has read the token yet.
    var customer = await HttpContext.AuthenticateAsync(CustomerSessionAuthentication.SchemeName);
    CustomerId? customerId = customer.Succeeded ? customer.Principal.CustomerId : null;

    var items = request.Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
    var result = await mediator.Send(new GetQuoteQuery(customerId, Currency.FromName(request.Currency), items), ct);
    return result.ToOk();
  }
}

public class QuoteRequest
{
  public string Currency { get; set; } = Core.CurrencyAggregate.Currency.Base.Name;
  public List<BookQuantityRequest> Items { get; set; } = [];
}

public class QuoteValidator : Validator<QuoteRequest>
{
  public QuoteValidator()
  {
    RuleFor(x => x.Currency).NotEmpty().NameOf<QuoteRequest, Currency>();
    RuleFor(x => x.Items).CartItems();
  }
}

public static class CartRules
{
  public const int MaxBooks = 100;

  public static void CartItems<T>(this IRuleBuilderInitial<T, List<BookQuantityRequest>> rule) =>
    rule.NotEmpty()
      .Must(items => items.Count <= MaxBooks).WithMessage($"At most {MaxBooks} different books.")
      .Must(items => items.DistinctBy(item => item.BookId).Count() == items.Count).WithMessage("Each book once.")
      .ForEach(item => item.SetValidator(new BookQuantityValidator()));
}
