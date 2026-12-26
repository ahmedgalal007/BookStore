using BookStore.Core.BookAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.Web.Orders;
using FluentValidation;

namespace BookStore.Web.PurchaseOrders;

public class PurchaseOrderRequest
{
  public int Id { get; set; }
}

/// <summary>What staff write in a draft.</summary>
public abstract class PurchaseOrderContent
{
  public List<BookQuantityRequest> Items { get; set; } = [];

  /// <summary>For the publisher</summary>
  public string? Notes { get; set; }

  public IReadOnlyList<BookQuantity> GetItems() =>
    Items.Select(item => new BookQuantity(BookId.From(item.BookId), item.Quantity)).ToList();
}

public class PurchaseOrderContentValidator : AbstractValidator<PurchaseOrderContent>
{
  private const int MaxItems = 500;

  public PurchaseOrderContentValidator()
  {
    RuleFor(x => x.Items).NotEmpty().Must(items => items is not { Count: > MaxItems })
      .WithMessage($"Must have at most {MaxItems} books.");
    RuleForEach(x => x.Items).SetValidator(new BookQuantityValidator());
    RuleFor(x => x.Notes).MaximumLength(PurchaseOrder.NotesMaxLength);
  }
}
