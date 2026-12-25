using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

internal static class ItemCodes
{
  /// <summary>The code of every book on the invoice, by book id. It fails when one, or the shipping's, is missing.</summary>
  public static async Task<Result<IReadOnlyDictionary<int, string>>> GetItemCodesAsync(
    this IReadRepository<Book> books, Invoice invoice, TaxProfile profile, CancellationToken ct)
  {
    var codes = (await books.ListAsync(new BooksByIdsSpec(invoice.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id.Value, book => book.ItemCode ?? profile.BookItemCode);
    if (codes.Values.Any(string.IsNullOrEmpty) || (invoice.ShippingFee > 0 && profile.ShippingItemCode.Length == 0))
    {
      return BusinessRule.Broken("einvoice.item_code_missing",
        "Every book, and the shipping, needs an item code that is registered with the tax authority.");
    }

    return codes;
  }
}
