using BookStore.Core.BookAggregate;
using BookStore.Core.CategoryAggregate;
using BookStore.Core.ContributorAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.CustomerReturnAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PayoutAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.PurchaseOrderAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Core.TaxAggregate;
using BookStore.Infrastructure.Activity;
using BookStore.Infrastructure.Data.Config;
using BookStore.Infrastructure.Shop;
using BookStore.Infrastructure.Staff;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace BookStore.Infrastructure.Data;
public class AppDbContext(DbContextOptions<AppDbContext> options)
  : IdentityDbContext<StaffUser, IdentityRole<int>, int>(options)
{
  public DbSet<Contributor> Contributors => Set<Contributor>();
  public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
  public DbSet<Category> Categories => Set<Category>();
  public DbSet<Publisher> Publishers => Set<Publisher>();
  public DbSet<BookSeries> BookSeries => Set<BookSeries>();
  public DbSet<Book> Books => Set<Book>();
  public DbSet<StockMovement> StockMovements => Set<StockMovement>();
  public DbSet<BookCover> BookCovers => Set<BookCover>();
  public DbSet<Customer> Customers => Set<Customer>();
  public DbSet<Order> Orders => Set<Order>();
  public DbSet<Invoice> Invoices => Set<Invoice>();
  public DbSet<Shipment> Shipments => Set<Shipment>();
  public DbSet<TaxProfile> TaxProfiles => Set<TaxProfile>();
  public DbSet<ElectronicInvoice> ElectronicInvoices => Set<ElectronicInvoice>();
  public DbSet<ElectronicCreditNote> ElectronicCreditNotes => Set<ElectronicCreditNote>();
  public DbSet<ElectronicReceipt> ElectronicReceipts => Set<ElectronicReceipt>();
  public DbSet<CustomerReturn> CustomerReturns => Set<CustomerReturn>();
  public DbSet<PublisherEarning> PublisherEarnings => Set<PublisherEarning>();
  public DbSet<Payout> Payouts => Set<Payout>();
  public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
  public DbSet<ActivityEntry> ActivityEntries => Set<ActivityEntry>();
  public DbSet<StaffSession> StaffSessions => Set<StaffSession>();
  public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
  public DbSet<CustomerSession> CustomerSessions => Set<CustomerSession>();
  public DbSet<OrderEmail> OrderEmails => Set<OrderEmail>();

  protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
  {
    configurationBuilder.RegisterAllInVogenEfCoreConverters();
    configurationBuilder.Properties<Currency>().HaveConversion<CurrencyCodeConverter>().HaveMaxLength(3);
    configurationBuilder.Properties<CustomerType>().HaveConversion<SmartEnumConverter<CustomerType>>();
    configurationBuilder.Properties<OrderStatus>().HaveConversion<SmartEnumConverter<OrderStatus>>();
    configurationBuilder.Properties<InvoiceStatus>().HaveConversion<SmartEnumConverter<InvoiceStatus>>();
    configurationBuilder.Properties<PaymentMethod>().HaveConversion<SmartEnumConverter<PaymentMethod>>();
    configurationBuilder.Properties<ShareBasis>().HaveConversion<SmartEnumConverter<ShareBasis>>();
    configurationBuilder.Properties<ShipmentStatus>().HaveConversion<SmartEnumConverter<ShipmentStatus>>();
    configurationBuilder.Properties<TaxpayerType>().HaveConversion<SmartEnumConverter<TaxpayerType>>();
    configurationBuilder.Properties<VatTreatment>().HaveConversion<SmartEnumConverter<VatTreatment>>();
    configurationBuilder.Properties<ElectronicInvoiceStatus>()
      .HaveConversion<SmartEnumConverter<ElectronicInvoiceStatus>>();
    configurationBuilder.Properties<ReturnStatus>().HaveConversion<SmartEnumConverter<ReturnStatus>>();
    configurationBuilder.Properties<ReturnReason>().HaveConversion<SmartEnumConverter<ReturnReason>>();
    configurationBuilder.Properties<PurchaseOrderStatus>().HaveConversion<SmartEnumConverter<PurchaseOrderStatus>>();
    configurationBuilder.Properties<StockPlace>().HaveConversion<SmartEnumConverter<StockPlace>>();
    configurationBuilder.Properties<StockReason>().HaveConversion<SmartEnumConverter<StockReason>>();
    configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    // Money: three decimals, because some Arab currencies have them.
    configurationBuilder.Properties<decimal>().HavePrecision(18, 3);
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
  }

  public override int SaveChanges() =>
        SaveChangesAsync().GetAwaiter().GetResult();
}
