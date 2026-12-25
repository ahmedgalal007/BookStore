using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;

namespace BookStore.Core.CustomerReturnAggregate;

/// <summary>
/// Delivered books that a customer gives back. Once received, it is also the record of what was credited
/// on the invoice.
/// </summary>
public class CustomerReturn : EntityBase<CustomerReturn, CustomerReturnId>, IAggregateRoot
{
  public const int NotesMaxLength = 1000;

  private readonly List<CustomerReturnLine> _lines = [];

  public OrderId OrderId { get; private set; }
  public InvoiceId InvoiceId { get; private set; }
  public ReturnStatus Status { get; private set; } = ReturnStatus.Requested;
  public ReturnReason Reason { get; private set; } = null!;
  public string? Notes { get; private set; }
  public DateTime CreatedAtUtc { get; private set; }
  public DateTime? ReceivedAtUtc { get; private set; }
  public IReadOnlyList<CustomerReturnLine> Lines => _lines;

  /// <summary>What the customer gets back, with VAT.</summary>
  public decimal Credit => _lines.Sum(line => line.Credit + line.CreditVat);
  public decimal CreditVat => _lines.Sum(line => line.CreditVat);

  private CustomerReturn() { }

  /// <param name="invoice">The invoice of the order that the books were delivered for.</param>
  /// <param name="items">The books, which the order must already have put aside for this return.</param>
  /// <param name="reason">Why the customer returns them.</param>
  /// <param name="notes">Free text.</param>
  /// <param name="nowUtc">The current time.</param>
  public CustomerReturn(Invoice invoice, IEnumerable<BookQuantity> items, ReturnReason reason, string? notes,
    DateTime nowUtc)
  {
    OrderId = invoice.OrderId;
    InvoiceId = invoice.Id;
    Reason = reason;
    Notes = string.IsNullOrWhiteSpace(notes) ? null : Guard.Against.StringTooLong(notes.Trim(), NotesMaxLength);
    CreatedAtUtc = nowUtc;
    _lines.AddRange(items.Select(item => new CustomerReturnLine(item.BookId, item.Quantity)));
  }

  /// <summary>Records what came back and credits it on the invoice. Books without an entry didn't come back.</summary>
  public Result Receive(IReadOnlyCollection<ReceivedCopies> received, Invoice invoice, DateTime nowUtc)
  {
    if (invoice.Id != InvoiceId) throw new ArgumentException("The return is for another invoice.", nameof(invoice));
    if (Status != ReturnStatus.Requested) return WrongStatus("received");

    foreach (var copies in received)
    {
      Guard.Against.Negative(copies.Restocked);
      Guard.Against.Negative(copies.Damaged);
      var line = _lines.SingleOrDefault(l => l.BookId == copies.BookId);
      if (line is null || received.Count(c => c.BookId == copies.BookId) > 1
        || (long)copies.Restocked + copies.Damaged > line.Quantity)
      {
        return BusinessRule.Broken("return.too_many_copies", "More copies came back than the return has.");
      }
    }

    if (received.All(copies => copies.Restocked + copies.Damaged == 0))
    {
      return BusinessRule.Broken("return.nothing_received", "Cancel the return if no copies came back.");
    }

    foreach (var copies in received)
    {
      var (credit, vat) = invoice.CreditReturn(copies.BookId, copies.Restocked + copies.Damaged);
      _lines.Single(line => line.BookId == copies.BookId).Receive(copies.Restocked, copies.Damaged, credit, vat);
    }

    ReceivedAtUtc = nowUtc;
    Status = ReturnStatus.Received;
    return Result.Success();
  }

  public Result Cancel()
  {
    if (Status != ReturnStatus.Requested) return WrongStatus("cancelled");

    Status = ReturnStatus.Cancelled;
    return Result.Success();
  }

  /// <summary>The copies that stay with the customer after the return was received or cancelled.</summary>
  public IReadOnlyList<BookQuantity> GetItemsNotReceived() =>
    _lines.Where(line => line.Quantity > line.ReceivedQuantity)
      .Select(line => new BookQuantity(line.BookId, line.Quantity - line.ReceivedQuantity))
      .ToList();

  private Result WrongStatus(string action) =>
    BusinessRule.Broken("return.wrong_status", $"A return that is {Status.Name} can't be {action}.");
}
