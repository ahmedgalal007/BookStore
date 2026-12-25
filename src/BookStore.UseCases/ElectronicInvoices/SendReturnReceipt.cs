using BookStore.Core;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;

namespace BookStore.UseCases.ElectronicInvoices;

/// <summary>
/// Sends the e-receipt for the books that came back. The tax authority must already have accepted the receipt of
/// their sale.
/// </summary>
public record SendReturnReceiptCommand(CustomerReturnId ReturnId) : ICommand<Result>;

public class SendReturnReceiptHandler(
  IRepository<ElectronicReceipt> receipts,
  IReadRepository<CustomerReturn> returns,
  IReceiptAuthority authority,
  TimeProvider clock) : ICommandHandler<SendReturnReceiptCommand, Result>
{
  public async ValueTask<Result> Handle(SendReturnReceiptCommand command, CancellationToken ct)
  {
    var customerReturn = await returns.GetByIdAsync(command.ReturnId, ct);
    if (customerReturn is null) return Result.NotFound();

    if (authority.Connection == TaxAuthorityConnection.NotConfigured)
    {
      return BusinessRule.Broken("receipt.not_configured", "The credentials of the point of sale are missing.");
    }

    if (customerReturn.Status != ReturnStatus.Received)
    {
      return BusinessRule.Broken("return.wrong_status", "Only a received return has a receipt.");
    }

    var sale = await receipts.FindCurrentAsync(DocumentNumber.ForInvoice(customerReturn.InvoiceId.Value), authority, ct);
    if (sale?.Status != ElectronicInvoiceStatus.Valid)
    {
      return BusinessRule.Broken("receipt.sale_not_valid", "The tax authority must accept the sale's receipt first.");
    }

    var data = new ReturnReceiptData(customerReturn, sale.Uuid!, sale.Content);
    return await authority.SendAsync(receipts, DocumentNumber.ForReturn(customerReturn.Id.Value),
      customerReturn.InvoiceId, customerReturn.Id, header => authority.PrepareReturn(data, header), clock, ct);
  }
}
