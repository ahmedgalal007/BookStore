using FluentValidation;

namespace BookStore.Web.Orders;

/// <summary>Copies of one book, in an order or a shipment.</summary>
public class BookQuantityRequest
{
  public int BookId { get; set; }
  public int Quantity { get; set; }
}

public class BookQuantityValidator : AbstractValidator<BookQuantityRequest>
{
  public BookQuantityValidator()
  {
    RuleFor(x => x.BookId).GreaterThan(0);
    RuleFor(x => x.Quantity).InclusiveBetween(1, ValidationRules.MaxQuantity);
  }
}
