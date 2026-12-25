namespace BookStore.UseCases.Staff;

/// <summary>What a member of staff may do. The API's endpoints and Admin's pages ask for one of these, never for a role.</summary>
public static class StaffPermissions
{
  /// <summary>Read the catalogue, customers, orders, shipments and exchange rates.</summary>
  public const string StoreView = "store.view";
  public const string CatalogManage = "catalog.manage";
  public const string StockAdjust = "stock.adjust";
  public const string CustomersManage = "customers.manage";
  public const string OrdersManage = "orders.manage";
  public const string ShipmentsManage = "shipments.manage";
  public const string InvoicesView = "invoices.view";
  public const string PaymentsManage = "payments.manage";
  public const string SalesView = "sales.view";
  public const string ExchangeRatesManage = "exchange_rates.manage";

  /// <summary>See what publishers are owed, set their share, and record what they were paid.</summary>
  public const string PayoutsManage = "payouts.manage";

  /// <summary>Change the company's tax details, and send invoices to the tax authority.</summary>
  public const string TaxManage = "tax.manage";

  /// <summary>See what every member of staff did.</summary>
  public const string ActivityView = "activity.view";
  public const string StaffManage = "staff.manage";
}
