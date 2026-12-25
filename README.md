# BookStore

An Arabic-first, mobile-friendly platform for a book distributor that sells books from many publishers to bookstores, libraries and end buyers.

Built on .NET 11 with [Ardalis Clean Architecture](https://github.com/ardalis/CleanArchitecture), Aspire, and EF Core on PostgreSQL or SQL Server.

## Run it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and Docker Desktop (or another Docker engine). Trust the local HTTPS certificate once:

```sh
dotnet dev-certs https --trust
```

Then start everything (database, API, admin, storefront and a test mailbox):

```sh
dotnet run --project src/BookStore.AspireHost
```

The Aspire dashboard opens with a link to each app. In Visual Studio, set `BookStore.AspireHost` as the startup project and press F5.

To use SQL Server instead of PostgreSQL, set `Database:Provider` to `SqlServer` in `src/BookStore.AspireHost/appsettings.json`, or for one run:

```sh
dotnet run --project src/BookStore.AspireHost -- --Database:Provider=SqlServer
```

Without Docker, `dotnet run --project src/BookStore.Web` runs the API alone on a local SQLite file.

## Projects

| Project | Purpose |
| --- | --- |
| `BookStore.Core` | Entities, value objects, domain events and interfaces |
| `BookStore.UseCases` | Commands and queries |
| `BookStore.Infrastructure` | EF Core, email and other external services |
| `BookStore.Migrations.Postgres`, `BookStore.Migrations.SqlServer` | Database migrations, one project per database |
| `BookStore.Web` | HTTP API (FastEndpoints), with docs at `/scalar` in Development |
| `BookStore.Admin` | Back office for the distributor (Blazor) |
| `BookStore.Storefront` | Customer site (Razor Pages) |
| `BookStore.AspireHost`, `BookStore.ServiceDefaults` | Aspire orchestration, telemetry, health checks and shared localization |

Admin and Storefront call the API over HTTP and never use the database directly.

The `Contributor` entity and everything named after it is the template's sample. It shows one feature through every layer; delete it once the first real feature is in place.

## Database migrations

Every model change needs a migration for both databases:

```sh
dotnet tool restore
dotnet ef migrations add <Name> -p src/BookStore.Migrations.Postgres -s src/BookStore.Migrations.Postgres -o Migrations
dotnet ef migrations add <Name> -p src/BookStore.Migrations.SqlServer -s src/BookStore.Migrations.SqlServer -o Migrations
```

They are applied at startup in Development. Elsewhere, set `Database:ApplyMigrationsOnStartup` to `true` or apply them during deployment.

SQL queries written by hand must work on both databases, so prefer LINQ.

## Languages

Admin and Storefront open in Arabic (`ar-EG`, right to left) and can be switched to English. Texts are in each project's `Resources/SharedResource.resx` (English) and `SharedResource.ar.resx` (Arabic).

## Tests

```sh
dotnet test
```

Functional tests run the API on PostgreSQL, SQL Server and SQLite. Without Docker, the PostgreSQL and SQL Server ones are skipped; set `REQUIRE_DOCKER_TESTS=true` to make that a failure. `BookStore.AspireTests` starts the whole system, so it always needs Docker and a trusted HTTPS certificate.
