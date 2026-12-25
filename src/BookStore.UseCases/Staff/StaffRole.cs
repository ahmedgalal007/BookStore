using static BookStore.UseCases.Staff.StaffPermissions;

namespace BookStore.UseCases.Staff;

/// <summary>
/// A job in the company and what it may do. A person can have several roles.
/// Changing a role's permissions needs only a change here. Adding or renaming a role also needs a database migration.
/// </summary>
public record StaffRole(int Id, string Name, IReadOnlyList<string> Permissions)
{
  public static readonly StaffRole Administrator = new(1, "Administrator",
    [StoreView, CatalogManage, StockAdjust, CustomersManage, OrdersManage, ShipmentsManage, InvoicesView,
      PaymentsManage, SalesView, ExchangeRatesManage, PayoutsManage, TaxManage, ActivityView, StaffManage]);

  public static readonly StaffRole Manager = new(2, "Manager",
    Administrator.Permissions.Where(permission => permission != StaffManage).ToList());

  public static readonly StaffRole CatalogEditor = new(3, "CatalogEditor", [StoreView, CatalogManage]);

  public static readonly StaffRole Sales = new(4, "Sales", [StoreView, CustomersManage, OrdersManage, InvoicesView]);

  public static readonly StaffRole Warehouse = new(5, "Warehouse", [StoreView, StockAdjust, ShipmentsManage]);

  public static readonly StaffRole Accountant = new(6, "Accountant",
    [StoreView, InvoicesView, PaymentsManage, SalesView, ExchangeRatesManage, PayoutsManage, TaxManage]);

  public static readonly IReadOnlyList<StaffRole> All =
    [Administrator, Manager, CatalogEditor, Sales, Warehouse, Accountant];

  public static IReadOnlyList<string> PermissionsOf(IReadOnlyCollection<string> roleNames) =>
    All.Where(role => roleNames.Contains(role.Name)).SelectMany(role => role.Permissions).Distinct().ToList();
}
