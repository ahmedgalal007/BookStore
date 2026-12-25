using BookStore.Core;
using BookStore.Core.BookAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.UseCases.Tax;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Sends the e-receipt of a delivered sale to a person. A receipt that was refused can be corrected and sent again;
/// one that was accepted can't.
/// </summary>
public record SendSaleReceiptCommand(InvoiceId InvoiceId) : ICommand<Result>;

public class SendSaleReceiptHandler(
  IRepository<ElectronicReceipt> receipts,
  IReadRepository<ElectronicInvoice> electronicInvoices,
  IReadRepository<Invoice> invoices,
  IReadRepository<Order> orders,
  IReadRepository<Customer> customers,
  IReadRepository<Book> books,
  IReadRepository<TaxProfile> profiles,
  IReceiptAuthority authority,
  TimeProvider clock) : ICommandHandler<SendSaleReceiptCommand, Result>
{
  public async ValueTask<Result> Handle(SendSaleReceiptCommand command, CancellationToken ct)
  {
    var invoice = await invoices.GetByIdAsync(command.InvoiceId, ct);
    if (invoice is null) return Result.NotFound();

    if (authority.Connection == TaxAuthorityConnection.NotConfigured)
    {
      return BusinessRule.Broken("receipt.not_configured", "The credentials of the point of sale are missing.");
    }

    var data = await PrepareAsync(invoice, ct);
    if (!data.IsSuccess) return Result.Invalid(data.ValidationErrors);

    return await authority.SendAsync(receipts, DocumentNumber.ForInvoice(invoice.Id.Value), invoice.Id, null,
      header => authority.Prepare(data.Value, header), clock, ct);
  }

  private async Task<Result<SaleReceiptData>> PrepareAsync(Invoice invoice, CancellationToken ct)
  {
    var profile = await profiles.GetOrDefaultAsync(ct);
    if (!profile.IssuesReceipts) return BusinessRule.Broken("receipt.turned_off", "E-receipts are turned off.");

    if (!profile.CanIssueElectronicInvoices)
    {
      return BusinessRule.Broken("einvoice.company_incomplete", "The company's own tax details are incomplete.");
    }

    // The tax authority wants the receipt when the goods are handed over.
    var order = await orders.GetByIdAsync(invoice.OrderId, ct)
      ?? throw new InvalidOperationException($"Invoice {invoice.Id.Value} has no order.");
    if (order.Status != OrderStatus.Delivered)
    {
      return BusinessRule.Broken("receipt.not_delivered", "The receipt is issued when the whole order is delivered.");
    }

    var customer = await customers.GetByIdAsync(invoice.CustomerId, ct)
      ?? throw new InvalidOperationException($"Invoice {invoice.Id.Value} has no customer.");
    var buyer = await CheckBuyerAsync(invoice, customer, ct);
    if (!buyer.IsSuccess) return buyer;

    var itemCodes = await books.GetItemCodesAsync(invoice, profile, ct);
    if (!itemCodes.IsSuccess) return Result.Invalid(itemCodes.ValidationErrors);

    return new SaleReceiptData(invoice, DocumentNumber.ForOrder(invoice.OrderId.Value), customer, profile,
      itemCodes.Value);
  }

  private async Task<Result> CheckBuyerAsync(Invoice invoice, Customer customer, CancellationToken ct)
  {
    if (customer.TaxpayerType != TaxpayerType.Person)
    {
      return BusinessRule.Broken("receipt.not_for_person",
        "Only sales to persons get a receipt. Companies and foreign buyers get an e-invoice.");
    }

    if ((await electronicInvoices.ListAsync(new ElectronicInvoicesByInvoiceSpec(invoice.Id), ct))
      .Any(document => document.CountsFor(authority.IsProduction)))
    {
      return BusinessRule.Broken("receipt.has_einvoice", "The sale was already sent as an e-invoice.");
    }

    return customer.TaxDetails?.TaxId is null
      && invoice.Total * invoice.ExchangeRate >= ElectronicReceipt.NationalIdThreshold
        ? BusinessRule.Broken("einvoice.national_id_needed",
          $"A person needs a national ID on receipts of {ElectronicReceipt.NationalIdThreshold} EGP or more.")
        : Result.Success();
  }
}
