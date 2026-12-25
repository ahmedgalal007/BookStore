namespace BookStore.Admin.Auth;

/// <summary>The permissions that the API gives and checks. Each is also the name of an authorization policy.</summary>
public static class Permission
{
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
  public const string PayoutsManage = "payouts.manage";
  public const string TaxManage = "tax.manage";
  public const string ActivityView = "activity.view";
  public const string StaffManage = "staff.manage";

  public static readonly string[] All = [StoreView, CatalogManage, StockAdjust, CustomersManage, OrdersManage,
    ShipmentsManage, InvoicesView, PaymentsManage, SalesView, ExchangeRatesManage, PayoutsManage, TaxManage,
    ActivityView, StaffManage];
}
