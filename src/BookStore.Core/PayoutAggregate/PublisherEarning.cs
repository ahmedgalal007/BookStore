using BookStore.Core.BookAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.PublisherAggregate;

namespace BookStore.Core.PayoutAggregate;

/// <summary>
/// What a publisher earned from one book on an invoice, in EGP. Returned copies are separate earnings with
/// negative numbers. The earnings of a void invoice don't count.
/// </summary>
public class PublisherEarning : EntityBase<PublisherEarning, PublisherEarningId>, IAggregateRoot
{
  public PublisherId PublisherId { get; private set; }
  public InvoiceId InvoiceId { get; private set; }

  /// <summary>Loaded only when a query asks for it.</summary>
  public Invoice? Invoice { get; private set; }
  public BookId BookId { get; private set; }
  public int Copies { get; private set; }
  public decimal Amount { get; private set; }
  public DateTime EarnedAtUtc { get; private set; }
  public DateOnly DueOn { get; private set; }

  /// <summary>Copies of this sale that came back.</summary>
  public int ReturnedCopies { get; private set; }

  private PublisherEarning() { }

  /// <param name="publisher">The book's publisher, whose current terms apply.</param>
  /// <param name="invoice">The invoice, which may be unsaved.</param>
  /// <param name="line">The book's line on the invoice.</param>
  /// <param name="soldOn">The business day of the invoice.</param>
  public PublisherEarning(Publisher publisher, Invoice invoice, InvoiceLine line, DateOnly soldOn)
  {
    var price = publisher.ShareBasis == ShareBasis.CoverPrice ? line.UnitPrice * line.Quantity : line.Total;

    PublisherId = publisher.Id;
    Invoice = invoice;
    BookId = line.BookId;
    Copies = line.Quantity;
    Amount = Currency.Base.Round(price * invoice.ExchangeRate * publisher.SharePercent / 100);
    EarnedAtUtc = invoice.IssuedAtUtc;
    DueOn = soldOn.AddDays(publisher.PaymentDays);
  }

  /// <summary>
  /// Takes back the publisher's share of returned copies. Save the earning it gives together with this one.
  /// </summary>
  public PublisherEarning Return(int copies, DateTime nowUtc)
  {
    Guard.Against.OutOfRange(copies, nameof(copies), 1, Copies - ReturnedCopies);

    // Counted from the total, so that returning every copy in parts gives back exactly the whole amount.
    var amountBefore = AmountOf(ReturnedCopies);
    ReturnedCopies += copies;

    return new PublisherEarning
    {
      PublisherId = PublisherId,
      InvoiceId = InvoiceId,
      BookId = BookId,
      Copies = -copies,
      Amount = amountBefore - AmountOf(ReturnedCopies),
      EarnedAtUtc = nowUtc,
      // Same day as the sale, so a sale that isn't due yet and its return cancel each other out.
      DueOn = DueOn
    };
  }

  private decimal AmountOf(int copies) => Currency.Base.Round(Amount * copies / Copies);
}
