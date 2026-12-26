namespace BookStore.UseCases;

/// <summary>The numbers people see on orders, invoices, shipments, returns and purchase orders, such as ORD-000012.</summary>
public static class DocumentNumber
{
  public static string ForOrder(int id) => $"ORD-{id:D6}";
  public static string ForInvoice(int id) => $"INV-{id:D6}";
  public static string ForShipment(int id) => $"SHP-{id:D6}";
  public static string ForReturn(int id) => $"RET-{id:D6}";
  public static string ForPurchaseOrder(int id) => $"PUR-{id:D6}";
}
