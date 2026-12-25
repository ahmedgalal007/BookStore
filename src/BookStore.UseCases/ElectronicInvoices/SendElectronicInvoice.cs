using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Tax;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Signs an invoice and sends it to the tax authority. An invoice that was refused can be corrected and sent
/// again; one that arrived can't.
/// </summary>
public record SendElectronicInvoiceCommand(InvoiceId InvoiceId) : ICommand<Result>;

public class SendElectronicInvoiceHandler(
  IRepository<ElectronicInvoice> documents,
  IReadRepository<Invoice> invoices,
  IReadRepository<Customer> customers,
  IReadRepository<Book> books,
  IReadRepository<TaxProfile> profiles,
  ITaxAuthority taxAuthority,
  TimeProvider clock) : ICommandHandler<SendElectronicInvoiceCommand, Result>
{
  public async ValueTask<Result> Handle(SendElectronicInvoiceCommand command, CancellationToken ct)
  {
    var invoice = await invoices.GetByIdAsync(command.InvoiceId, ct);
    if (invoice is null) return Result.NotFound();

    if (taxAuthority.Connection == TaxAuthorityConnection.NotConfigured)
    {
      return BusinessRule.Broken("einvoice.not_configured", "The tax authority's credentials are missing.");
    }

    var started = invoice.StartSendingToTaxAuthority();
    if (!started.IsSuccess) return started;

    var content = await PrepareAsync(invoice, ct);
    if (!content.IsSuccess) return Result.Invalid(content.ValidationErrors);

    var isProduction = taxAuthority.Connection == TaxAuthorityConnection.Production;
    var now = clock.GetUtcNow().UtcDateTime;
    var document = (await documents.ListAsync(new ElectronicInvoicesByInvoiceSpec(invoice.Id), ct))
      .SingleOrDefault(d => d.IsProduction == isProduction);

    // Saved before it is sent, so that a lost answer or a crash can't make us forget that it may have arrived.
    if (document is null)
    {
      document = await documents.AddAsync(new ElectronicInvoice(invoice.Id, isProduction, content.Value, now), ct);
    }
    else
    {
      var again = document.SendAgain(content.Value, now);
      if (!again.IsSuccess) return again;
      await documents.SaveChangesAsync(ct);
    }

    // From here on the document may be on its way, so a closed browser must not stop us from noting the answer.
    var outcome = await taxAuthority.SendAsync(content.Value, CancellationToken.None);
    switch (outcome)
    {
      case SendOutcome.Received received:
        document.MarkReceived(received.Document.Uuid, received.Document.LongId);
        await documents.SaveChangesAsync(CancellationToken.None);
        return Result.Success();

      case SendOutcome.Refused refused:
        document.MarkFailed(refused.Error);
        await documents.SaveChangesAsync(CancellationToken.None);
        return BusinessRule.Broken("einvoice.refused", refused.Error);

      default:
        return BusinessRule.Broken("einvoice.no_answer",
          "The tax authority didn't answer. Check the status before sending it again.");
    }
  }

  private async Task<Result<string>> PrepareAsync(Invoice invoice, CancellationToken ct)
  {
    var profile = await profiles.GetOrDefaultAsync(ct);
    if (!profile.CanIssueElectronicInvoices)
    {
      return BusinessRule.Broken("einvoice.company_incomplete", "The company's own tax details are incomplete.");
    }

    var customer = await customers.GetByIdAsync(invoice.CustomerId, ct)
      ?? throw new InvalidOperationException($"Invoice {invoice.Id.Value} has no customer.");
    var buyer = CheckBuyer(invoice, customer, profile);
    if (!buyer.IsSuccess) return buyer;

    var itemCodes = (await books.ListAsync(new BooksByIdsSpec(invoice.Lines.Select(l => l.BookId)), ct))
      .ToDictionary(book => book.Id.Value, book => book.ItemCode ?? profile.BookItemCode);
    if (itemCodes.Values.Any(string.IsNullOrEmpty)
      || (invoice.ShippingFee > 0 && profile.ShippingItemCode.Length == 0))
    {
      return BusinessRule.Broken("einvoice.item_code_missing",
        "Every book, and the shipping, needs an item code that is registered with the tax authority.");
    }

    return taxAuthority.Prepare(new ElectronicInvoiceData(invoice, DocumentNumber.ForInvoice(invoice.Id.Value),
      customer, profile, itemCodes));
  }

  private static Result CheckBuyer(Invoice invoice, Customer customer, TaxProfile profile)
  {
    var type = customer.TaxDetails?.Type
      ?? (customer.Type == CustomerType.Individual ? TaxpayerType.Person : null);
    if (type is null)
    {
      return BusinessRule.Broken("einvoice.customer_incomplete", "The customer's tax details are missing.");
    }

    if (type == TaxpayerType.Person && customer.TaxDetails?.TaxId is null
      && invoice.Total * invoice.ExchangeRate >= profile.NationalIdThreshold)
    {
      return BusinessRule.Broken("einvoice.national_id_needed",
        $"A person needs a national ID on invoices of {profile.NationalIdThreshold} EGP or more.");
    }

    return Result.Success();
  }
}
