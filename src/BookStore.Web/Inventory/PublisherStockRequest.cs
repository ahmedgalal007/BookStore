using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Web.Orders;
using FluentValidation;

namespace BookStore.Web.Inventory;

/// <summary>Copies of several books of one publisher.</summary>
public abstract class PublisherStockRequest
{
  /// <summary>The publisher</summary>
  public int Id { get; set; }
  public List<BookQuantityRequest> Items { get; set; } = [];

  /// <summary>Such as the number of the delivery note</summary>
  public string? Note { get; set; }

  public IReadOnlyList<BookQuantity> GetItems() =>
    Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
}

public abstract class PublisherStockValidator<TRequest> : Validator<TRequest> where TRequest : PublisherStockRequest
{
  private const int MaxItems = 500;

  protected PublisherStockValidator(int minQuantity)
  {
    RuleFor(x => x.Items).NotNull().Must(items => items is not { Count: > MaxItems })
      .WithMessage($"Must have at most {MaxItems} books.");
    RuleForEach(x => x.Items).ChildRules(item =>
    {
      item.RuleFor(x => x.BookId).GreaterThan(0);
      item.RuleFor(x => x.Quantity).InclusiveBetween(minQuantity, ValidationRules.MaxQuantity);
    });
    RuleFor(x => x.Note).MaximumLength(StockMovement.NoteMaxLength);
  }
}
