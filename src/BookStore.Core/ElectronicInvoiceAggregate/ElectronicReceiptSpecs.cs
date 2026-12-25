using BookStore.Core.InvoiceAggregate;

namespace BookStore.Core.ElectronicInvoiceAggregate;

public class ElectronicReceiptByNumberSpec : SingleResultSpecification<ElectronicReceipt>
{
  public ElectronicReceiptByNumberSpec(string number, bool isProduction) =>
    Query.Where(receipt => receipt.Number == number && receipt.IsProduction == isProduction);
}

public class ElectronicReceiptsByInvoiceSpec : Specification<ElectronicReceipt>
{
  public ElectronicReceiptsByInvoiceSpec(InvoiceId invoiceId) =>
    Query.Where(receipt => receipt.InvoiceId == invoiceId);
}

public class LastElectronicReceiptSpec : SingleResultSpecification<ElectronicReceipt>
{
  public LastElectronicReceiptSpec(string deviceSerialNumber, bool isProduction) =>
    Query.Where(receipt => receipt.DeviceSerialNumber == deviceSerialNumber && receipt.IsProduction == isProduction)
      .OrderByDescending(receipt => receipt.Sequence)
      .Take(1);
}
