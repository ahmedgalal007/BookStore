using BookStore.Core.BookAggregate;
using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.PayoutAggregate;

/// <summary>The earning from selling a book on an invoice, without its returns.</summary>
public class PublisherSaleSpec : SingleResultSpecification<PublisherEarning>
{
  public PublisherSaleSpec(InvoiceId invoiceId, BookId bookId) =>
    Query.Where(earning => earning.InvoiceId == invoiceId && earning.BookId == bookId && earning.Copies > 0);
}
