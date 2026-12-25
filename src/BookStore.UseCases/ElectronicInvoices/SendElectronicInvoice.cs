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
  IReadRepository<ElectronicReceipt> receipts,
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

    // Receipts can have been turned off since. A sale must never be registered as both.
    if ((await receipts.ListAsync(new ElectronicReceiptsByInvoiceSpec(invoice.Id), ct))
      .Any(receipt => receipt.CountsFor(taxAuthority.IsProduction)))
    {
      return BusinessRule.Broken("einvoice.has_receipt", "The sale already has an e-receipt.");
    }

    var content = await PrepareAsync(invoice, ct);
    if (!content.IsSuccess) return Result.Invalid(content.ValidationErrors);

    var now = clock.GetUtcNow().UtcDateTime;
    return await taxAuthority.SendAsync<ElectronicInvoice, ElectronicInvoiceId>(documents,
      await documents.FindCurrentAsync(invoice.Id, taxAuthority, ct),
      () => new ElectronicInvoice(invoice.Id, taxAuthority.IsProduction, content.Value, now), content.Value, now, ct);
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

    var itemCodes = await books.GetItemCodesAsync(invoice, profile, ct);
    if (!itemCodes.IsSuccess) return Result.Invalid(itemCodes.ValidationErrors);

    return taxAuthority.Prepare(new ElectronicInvoiceData(invoice, DocumentNumber.ForInvoice(invoice.Id.Value),
      customer, profile, itemCodes.Value));
  }

  private static Result CheckBuyer(Invoice invoice, Customer customer, TaxProfile profile)
  {
    var type = customer.TaxpayerType;
    if (type is null)
    {
      return BusinessRule.Broken("einvoice.customer_incomplete", "The customer's tax details are missing.");
    }

    if (type == TaxpayerType.Person && profile.IssuesReceipts)
    {
      return BusinessRule.Broken("einvoice.needs_receipt", "Sales to persons get an e-receipt, not an e-invoice.");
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
