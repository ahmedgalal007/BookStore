using BookStore.Core.Interfaces;
using BookStore.Core.Services;
using BookStore.Infrastructure.Data;
using BookStore.Infrastructure.Data.Queries;
using BookStore.UseCases.Books;
using BookStore.UseCases.Contributors.List;
using BookStore.UseCases.Customers;
using BookStore.UseCases.Invoices;
using BookStore.UseCases.Orders;
using BookStore.UseCases.Publishers;
using BookStore.UseCases.Sales;
using BookStore.UseCases.Shipments;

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
    services.AddScoped<IDomainEventDispatcher, MediatorDomainEventDispatcher>();

    services.AddDbContext<AppDbContext>((serviceProvider, options) => options
      .UseBookStoreDatabase(provider, connectionString)
      .AddInterceptors(serviceProvider.GetRequiredService<EventDispatchInterceptor>()));

    services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>))
           .AddScoped(typeof(IReadRepository<>), typeof(EfRepository<>))
           .AddScoped<IListContributorsQueryService, ListContributorsQueryService>()
           .AddScoped<IPublisherQueryService, PublisherQueryService>()
           .AddScoped<IBookQueryService, BookQueryService>()
           .AddScoped<ICustomerQueryService, CustomerQueryService>()
           .AddScoped<IOrderQueryService, OrderQueryService>()
           .AddScoped<IShipmentQueryService, ShipmentQueryService>()
           .AddScoped<IInvoiceQueryService, InvoiceQueryService>()
           .AddScoped<ISalesReportQueryService, SalesReportQueryService>()
           .AddSingleton(TimeProvider.System)
           .AddScoped<IDeleteContributorService, DeleteContributorService>();

    logger.LogInformation("{Project} services registered with the {DatabaseProvider} database provider",
      "Infrastructure", provider);

    return services;
  }
}
