using System.Net.Sockets;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

// Postgres (default) or SqlServer. Change it in appsettings.json or with --Database:Provider=SqlServer.
var databaseProvider = builder.Configuration["Database:Provider"] ?? "Postgres";

// A persistent container keeps its data between runs. Tests turn this off to start empty.
var containerLifetime = builder.Configuration.GetValue("Database:PersistContainer", true)
  ? ContainerLifetime.Persistent
  : ContainerLifetime.Session;

IResourceBuilder<IResourceWithConnectionString> bookStoreDb = databaseProvider switch
{
  "Postgres" => builder.AddPostgres("postgres")
    .WithLifetime(containerLifetime)
    .AddDatabase("bookstore"),
  "SqlServer" => builder.AddSqlServer("sqlserver")
    .WithLifetime(containerLifetime)
    .AddDatabase("bookstore"),
  _ => throw new InvalidOperationException(
    $"Database:Provider is '{databaseProvider}', but it must be Postgres or SqlServer.")
};

// Papercut SMTP container for email testing
var papercut = builder.AddContainer("papercut", "jijiechen/papercut", "latest")
  .WithEndpoint("smtp", e =>
  {
    e.TargetPort = 25;   // container port
    e.Port = 25;         // host port
    e.Protocol = ProtocolType.Tcp;
    e.UriScheme = "smtp";
  })
  .WithEndpoint("ui", e =>
  {
    e.TargetPort = 37408;
    e.Port = 37408;
    e.UriScheme = "http";
  });

// The API
var web = builder.AddProject<Projects.BookStore_Web>("web")
  .WithReference(bookStoreDb)
  .WithEnvironment("Database__Provider", databaseProvider)
  .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
  .WithEnvironment("Papercut__Smtp__Url", papercut.GetEndpoint("smtp"))
  .WithHttpHealthCheck("/health")
  .WaitFor(bookStoreDb)
  .WaitFor(papercut);

// The distributor's back office (Blazor)
builder.AddProject<Projects.BookStore_Admin>("admin")
  .WithReference(web)
  .WithHttpHealthCheck("/health")
  .WaitFor(web);

// The customer site (Razor Pages)
var storefront = builder.AddProject<Projects.BookStore_Storefront>("storefront")
  .WithReference(web)
  .WithHttpHealthCheck("/health")
  .WaitFor(web);

// The API puts links to the storefront in its emails to customers.
web.WithEnvironment("Shop__StorefrontUrl", storefront.GetEndpoint("https"));

builder
  .Build()
  .Run();
