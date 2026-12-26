using BookStore.Core.Interfaces;
using BookStore.Core.Services;
using BookStore.Infrastructure.Activity;
using BookStore.Infrastructure.Catalog;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Data.Queries;
using BookStore.Infrastructure.Eta;
using BookStore.Infrastructure.Shop;
using BookStore.Infrastructure.Staff;
using BookStore.UseCases.Activity;
using BookStore.UseCases.Books;
using BookStore.UseCases.Categories;
using BookStore.UseCases.Contributors.List;
using BookStore.UseCases.Customers;
using BookStore.UseCases.ElectronicInvoices;
using BookStore.UseCases.Inventory;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Payouts;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.PurchaseOrders;
using BookStore.UseCases.Returns;
using BookStore.UseCases.Sales;
using BookStore.UseCases.Shipments;
using BookStore.UseCases.Shop;
using BookStore.UseCases.Shop.Accounts;
using BookStore.UseCases.Shop.OrderEmails;
using BookStore.UseCases.Staff;
using BookStore.UseCases.Tax;
using Microsoft.AspNetCore.Identity;

namespace BookStore.Infrastructure;
public static class InfrastructureServiceExtensions
{
  public const string ConnectionStringName = "bookstore";

  public static IServiceCollection AddInfrastructureServices(
    this IServiceCollection services,
    ConfigurationManager config,
    ILogger logger)
  {
    var provider = config.GetValue<DatabaseProvider?>("Database:Provider")
      ?? throw new InvalidOperationException("Database:Provider must be Postgres, SqlServer or Sqlite.");
    var connectionString = config.GetConnectionString(ConnectionStringName);
    Guard.Against.NullOrWhiteSpace(connectionString);

    services.AddScoped<EventDispatchInterceptor>();
    services.AddScoped<ActivityRecorder>();
    services.AddScoped<IDomainEventDispatcher, MediatorDomainEventDispatcher>();

    services.AddDbContext<AppDbContext>((serviceProvider, options) => options
      .UseBookStoreDatabase(provider, connectionString)
      .AddInterceptors(serviceProvider.GetRequiredService<EventDispatchInterceptor>(),
        serviceProvider.GetRequiredService<ActivityRecorder>()));

    services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>))
           .AddScoped(typeof(IReadRepository<>), typeof(EfRepository<>))
           .AddScoped<IListContributorsQueryService, ListContributorsQueryService>()
           .AddScoped<IPublisherQueryService, PublisherQueryService>()
           .AddScoped<ICategoryQueryService, CategoryQueryService>()
           .AddScoped<IBookQueryService, BookQueryService>()
           .AddScoped<IInventoryQueryService, InventoryQueryService>()
           .AddScoped<ICustomerQueryService, CustomerQueryService>()
           .AddScoped<IOrderQueryService, OrderQueryService>()
           .AddScoped<IShipmentQueryService, ShipmentQueryService>()
           .AddScoped<IReturnQueryService, ReturnQueryService>()
           .AddScoped<IInvoiceQueryService, InvoiceQueryService>()
           .AddScoped<ISalesReportQueryService, SalesReportQueryService>()
           .AddScoped<IVatReportQueryService, VatReportQueryService>()
           .AddScoped<IPayoutQueryService, PayoutQueryService>()
           .AddScoped<IPurchaseOrderQueryService, PurchaseOrderQueryService>()
           .AddScoped<IActivityQueryService, ActivityQueryService>()
           .AddSingleton<IHtmlCleaner, HtmlCleaner>()
           .AddSingleton<ICoverPictureMaker, CoverPictureMaker>()
           .AddSingleton(TimeProvider.System)
           .AddScoped<IDeleteContributorService, DeleteContributorService>();

    services.Configure<EtaOptions>(config.GetSection(EtaOptions.SectionName));
    services.AddHttpClient(EtaClient.HttpClientName);
    services.AddSingleton<EtaClient>()
            .AddSingleton<ITaxAuthority, EtaTaxAuthority>()
            .AddSingleton<EtaPointOfSaleClient>()
            .AddSingleton<IReceiptAuthority, EtaReceiptAuthority>()
            .AddHostedService<ElectronicInvoiceStatusChecker>()
            .AddHostedService<ElectronicReceiptSender>();

    services.AddIdentityCore<StaffUser>(options =>
      {
        options.User.RequireUniqueEmail = true;

        // Length protects better than forced symbols, which people answer with "Password1!".
        options.Password.RequiredLength = 10;
        options.Password.RequiredUniqueChars = 5;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
      })
      .AddRoles<IdentityRole<int>>()
      .AddEntityFrameworkStores<AppDbContext>();
    services.AddScoped<IStaffAccounts, StaffAccounts>()
            .AddScoped<IStaffSessions, StaffSessions>();

    var shop = config.GetSection("Shop").Get<ShopSettings>() ?? new ShopSettings();
    Guard.Against.Negative(shop.ShippingFee, message: "Shop:ShippingFee can't be negative.");
    services.AddSingleton(shop)
            .AddScoped<ICustomerAccounts, CustomerAccounts>()
            .AddScoped<ICustomerSessions, CustomerSessions>()
            .AddScoped<IOrderEmails, OrderEmails>()
            .AddSingleton<OrderEmailSender>()
            .AddHostedService(provider => provider.GetRequiredService<OrderEmailSender>());

    logger.LogInformation("{Project} services registered with the {DatabaseProvider} database provider",
      "Infrastructure", provider);

    return services;
  }
}
