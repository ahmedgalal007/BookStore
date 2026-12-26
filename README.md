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
| `BookStore.Admin` | Back office for the distributor (Blazor with MudBlazor) |
| `BookStore.Storefront` | Customer site (Razor Pages) |
| `BookStore.AspireHost`, `BookStore.ServiceDefaults` | Aspire orchestration, telemetry, health checks and shared localization |

Admin and Storefront call the API over HTTP and never use the database directly.

## Descriptions and pictures of books

The book form in Admin has a text editor for the description and one main picture. The storefront shows both on the book's page, and the picture in the list of books. A book without a picture gets a cover with its title.

- The description is saved as HTML of up to 20,000 characters. The API keeps only paragraphs, two levels of headings, lists, quotes, links, bold, italic and underlined text, and removes everything else, whoever sends it. To allow more, change `HtmlCleaner` in `BookStore.Infrastructure/Catalog` and the editor together.
- Each paragraph takes its direction from its own text, so Arabic and English can be mixed.
- A picture can be a JPEG, PNG or WebP file of up to 10 MB. The API saves it as WebP in two sizes, without data such as where a photo was taken. The original file isn't kept.
- Pictures are in the database, so its backups include them. Each has its own address, `/covers/<id>`, that browsers keep for a year. A new picture gets a new address.

The editor is [Tiptap](https://tiptap.dev), which is free for commercial use under the MIT license. Its script `wwwroot/js/rich-text-editor.js` is built from `src/BookStore.Admin/RichTextEditor`. Only after a change there, you need [Node.js](https://nodejs.org) to build it again:

```sh
cd src/BookStore.Admin/RichTextEditor
npm ci
npm run build
```

## Categories

Staff keep the list of categories on Admin's Categories page, and choose them on the forms of books and series. A book or series can be in up to 10.

- **All books of a series are in the categories of the series too**, so a category that fits the whole series is set once.
- The storefront lists the categories that have books for sale, and each has its own address, `/?categoryId=<id>`.
- Two categories can't have the same name. There are no categories within categories.
- Removing a category keeps its books and series.

## Orders, sales, shipping and returns

1. An **order** starts as Pending. It copies the book prices, the customer's discount and the exchange rate, so later changes don't affect it.
2. **Confirming** it takes the copies out of the stock and issues the **invoice**, in one transaction.
3. **Shipments** carry all or part of the order: Preparing, Shipped, Delivered. The order's status follows them.
4. **Payments** and refunds are recorded on the invoice, in its currency.
5. An order can be **cancelled** until something is in a shipment. The stock is returned and the invoice becomes void.
6. Books can be **returned** after delivery. A return starts as Requested and reserves the copies, so nobody can return them twice. When the books arrive, count the good and the damaged copies. Both are credited on the invoice at the price they were sold for, but only the good ones go back to the stock. Copies that didn't come back, or that you don't accept, stay with the customer.

A return lowers what the customer owes. If they had already paid, the invoice shows the amount to refund until the refund is recorded on it. The invoice's total and lines stay as issued: the received return (`CustomerReturn`) is the record of the credit. Shipping fees aren't credited, and there is no time limit on returns.

Amounts are in EGP by default. To sell in another currency, set its rate under Exchange rates first. The sales report converts everything to EGP at each order's own rate. Its tables subtract the books that were returned in the period.

The API answers a broken business rule with a 400 problem that has a `code`, such as `book.insufficient_stock`, and answers 409 with the code `concurrency` when two people change the same record at once. Admin translates the codes with the `Error_` texts in its resources.

In Development, the database starts with a few made-up publishers, books and customers.

## Inventory

Admin's Inventory pages show the copies of every book in the warehouse and at its publisher, the totals of each publisher, and every movement.

| Number | Meaning |
| --- | --- |
| For sale | Copies in the warehouse that can still be sold. This is the book's stock everywhere else |
| Reserved for orders | Copies of confirmed orders that haven't been shipped |
| In the warehouse | Both together, so what a count of the shelf should find |
| At the publisher | What the publisher last said it has, less what it delivered since. "Not known" until staff enter it |

- **Receive from publisher** and **Send back to publisher** take a list of one publisher's books. They change the warehouse and the publisher's own stock together, for the whole list or not at all.
- **Publisher's own stock** is entered by staff. It is only for information: customers can't order copies that are still at the publisher.
- **Count** compares the shelf with the system. It is refused when copies came or left during the count, or when confirmed orders need more copies than were found.
- **Adjust stock** is for damaged and lost copies, and corrections.
- A book with a **low stock level** is listed as low when that many copies or fewer are for sale. Admin's home page shows how many are.
- Every change is a `StockMovement` with its reason and the new balance, saved together with the change. Code changes the stock only through the methods of `Book`, so none is missed. The history of older books starts with an opening balance from the day of the update.

Receiving and returning books doesn't change what a publisher is owed: that follows from sales. There is one warehouse.

## Purchase orders

A purchase order asks one publisher for books. Start it with "Order low stock" on the Inventory page, or under Purchase orders.

1. A **draft** is filled with the publisher's low books. Each gets enough copies to reach twice its low stock level, counting those for sale and those already on order. Change the books and numbers as you like.
2. Print it or save it as PDF, send it to the publisher yourself, and **mark it as sent**, with the expected day if there is one. It can't be changed after that, and its copies show as "On order" in the inventory. The system doesn't contact the publisher. The printed order has your company's name from the tax settings.
3. **Receive** each delivery on the order's page. The copies are added to the warehouse and taken off the publisher's own stock, as with "Receive from publisher". An order takes no more copies than were ordered; enter extra ones with "Receive from publisher".
4. When the rest isn't coming, stop waiting for it. What arrived stays in the warehouse.

A sent order is late from the day after its expected day until everything arrived. Orders have no prices, because a publisher is paid a share of the sales. Staff who can change the inventory (`stock.adjust`) can also create, send, receive and cancel purchase orders.

## Look of the storefront

- The colours, fonts and corners are variables at the top of `src/BookStore.Storefront/wwwroot/css/site.css`. The shop's name is `AppName` in the storefront's resource files.
- The picture on the home page is `wwwroot/img/shelf.svg`, and its headline is `HomeTitle` in the resource files.
- The fonts, Rakkas for headings and IBM Plex Sans Arabic for the rest, are served by the storefront itself.
- A book without a picture gets one of six drawn covers. It keeps the same one on every page.

### Search engines

Every storefront page except the error page describes itself to search engines with [schema.org](https://schema.org) data, as JSON-LD in the page's head. `StructuredData.cs` writes it.

- A book is a `Product` and a `Book` with its title, author, publisher, series, categories, description, picture, ISBN, price and stock. A book without a price is only a `Book`, because Google reports a product without a price as an error.
- An ISBN is only sent when its check digit is right. It can be entered with or without hyphens, and an old 10-digit one is sent as 13 digits.
- Lists of books send their books in order, and books and filtered lists send the path that leads to them. The other pages send only their name and address.
- Every book is described as new.
- Set the storefront's `Shop:StorefrontUrl` to its public address, such as `https://shop.example.com`. Without it, the addresses in the data are those of the request, which can be wrong behind a proxy.
- Search engines see the Arabic pages with prices in EGP, because language and currency are cookies.

Check a public page with Google's [Rich Results Test](https://search.google.com/test/rich-results).

## Ordering on the storefront

Visitors browse the books and fill a cart without an account. To order, they register with an email and password, then give a phone and an address. The order arrives in Admin as Pending, and staff confirm it like any other.

- Customers see their orders, shipments with tracking numbers, and what is still to be paid. They can cancel an order until staff confirm it.
- **Nothing is paid online.** Staff record the payment on the invoice, as for other orders.
- A new customer has no discount. To give one, edit the customer in Admin. Registering never takes over a customer that staff entered, even with the same email.
- Prices can be shown in EGP and every currency with an exchange rate.
- Customers never see the size of the stock, except when they ask for more copies than there are. The stock is taken when staff confirm the order, so two customers can both order the last copy.
- Customer sessions end after 30 days without use. Five wrong passwords lock the account for 15 minutes. "Forgot your password?" emails a link that works for an hour. In Development it arrives in the test mailbox.

The storefront uses the API's `/Shop` endpoints. A customer's token doesn't open the staff endpoints, and a staff token doesn't open the customers' ones.

Settings of the API:

| Setting | Purpose |
| --- | --- |
| `Shop:ShippingFee` | Shipping for each storefront order, in EGP. It is 0 until you change it, and customers then see "Free" |
| `Shop:StorefrontUrl` | The storefront's public address, for links in emails. Aspire sets it |
| `Shop:EmailFrom` | The sender of emails to customers: an address, or `Name <address>` |
| `Mailserver:Hostname`, `Mailserver:Port` | The mail server. Port 465 is encrypted from the start; other ports switch to encryption when the server offers it |
| `Mailserver:Username`, `Mailserver:Password` | For a mail server that needs a sign-in. The API then refuses a connection without encryption. Signing in with OAuth is not supported |

Serve the storefront over HTTPS, because its cookies need it, and [keep its data protection keys](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview) as for Admin. Limit the number of requests per visitor to the sign-in and registration pages at your proxy.

### Emails about orders

Customers get an email when staff confirm their order, and one for each parcel that leaves, with its carrier and tracking number. Each email is in Arabic and then English. It goes to the email in the customer's record, so also to the customers that staff entered; a customer without an email gets nothing. Customers with a storefront account also get a link to the order.

- The email is saved with the order and sent within seconds. Staff can go on working while the mail server is down.
- A failed email is tried again five times over almost a day. After that the API logs an error and gives up.
- Nothing is sent about an order that was cancelled, or a parcel that was delivered, before its email went out.
- In Development, the emails arrive in the test mailbox.

To change the texts, edit `OrderEmailText` in `BookStore.UseCases/Shop/OrderEmails`.

For real emails, use the SMTP details of your mail provider and keep the password outside the repository:

```sh
dotnet user-secrets set "Mailserver:Hostname" "smtp.example.com" --project src/BookStore.Web
dotnet user-secrets set "Mailserver:Port" "587" --project src/BookStore.Web
dotnet user-secrets set "Mailserver:Username" "..." --project src/BookStore.Web
dotnet user-secrets set "Mailserver:Password" "..." --project src/BookStore.Web
```

User secrets are only read in Development. Elsewhere, set environment variables such as `Mailserver__Password`. Providers usually refuse a sender that isn't yours, so set `Shop:EmailFrom` to an address that the account may send from.

## Publisher payouts

Confirming an order also saves each publisher's share of it, in EGP at the order's exchange rate. Admin's Publisher payouts page shows what every publisher is owed, how much of it is due, and a statement for any period.

- **Terms** are set per publisher: a percentage, whether it is taken from the sale price (after the customer's discount) or the cover price (before it), and the days from the invoice until it is due. A new publisher starts with 60% of the sale price after 30 days. New terms apply only to orders confirmed later.
- The share is owed from the invoice on, whether or not the customer has paid. Shipping fees are not shared, and a cancelled order is not owed.
- **Payouts** are records of money already paid; nothing is sent to a bank. A payout can't be more than what is owed. One recorded by mistake can be cancelled, and stays on the statement.
- Receiving a return takes back the publisher's share of its copies, damaged ones too. If the publisher was already paid for them, the balance goes below zero and later sales make up for it.

## Tax and e-invoicing

**VAT** is off until you turn it on in Admin under Tax and e-invoicing. After that:

- Books stay exempt, because Law 67 of 2016 exempts books, newspapers and magazines (exempt list, item 26). Turn on "VAT applies" for other goods, such as stationery.
- VAT is added to the prices, which don't include it. Shipping has its own switch.
- Sales to a customer whose tax details say Foreigner are exports, at 0%.
- An order gets its VAT when it is created, and again when it is confirmed, so the invoice follows the settings of its own day. Code that adds lines to an order must call `Order.ApplyVat`. The storefront's cart works out the same VAT before there is an order.
- `Total` on order and invoice lines is before VAT. `Total` on the order and the invoice includes it.
- A return gives back the VAT of the returned copies too. The VAT report subtracts it in the period the books came back.

The VAT report has the sales side of the monthly return.

**E-invoices** go to the Egyptian Tax Authority's system from the invoice's page. The API signs the invoice, sends it, and then asks for its status every minute. If the answer to a sent invoice is lost, it is never sent again before the tax authority has been asked whether it arrived. An order can't be cancelled while its e-invoice is active.

A **credit note** tells the tax authority about returned books. When a return is received and the tax authority has accepted its invoice, send the note from the return on the order's page. The Returns page shows which are missing. The note is made from the invoice as it was sent, because the tax authority allows only quantities and amounts to differ. An invoice can't be cancelled at the tax authority while it has an active credit note.

Before the first e-invoice, the company needs:

1. An account on the e-invoicing portal, with this system registered there as an ERP. The portal gives a client ID and a client secret.
2. An e-seal certificate, as a file or a USB token whose driver shows it in the certificate store of the computer that runs the API.
3. Item codes for books and shipping, registered on the portal.
4. The company's details under Tax and e-invoicing, and the tax details of each customer under Customers.

Keep the credentials outside the repository:

```sh
dotnet user-secrets set "ElectronicInvoicing:ClientId" "..." --project src/BookStore.Web
dotnet user-secrets set "ElectronicInvoicing:ClientSecret" "..." --project src/BookStore.Web
dotnet user-secrets set "ElectronicInvoicing:CertificateThumbprint" "..." --project src/BookStore.Web
```

For a file, set `CertificateFile` and `CertificatePassword` instead of `CertificateThumbprint`. Everything goes to the tax authority's test system until `ElectronicInvoicing:IsProduction` is `true`. Without a certificate, the test system still gets unsigned invoices, so you can try the connection first.

**E-receipts** are for sales to persons. The tax authority names the companies that must issue them, so they are off until you turn them on under Tax and e-invoicing. From then on:

- A sale to a person gets a receipt instead of an e-invoice. A person is a customer whose tax details say Person, or an Individual without tax details. Companies and foreign buyers keep the e-invoice.
- The API sends the receipt within a minute after the whole order is delivered, and then asks for its status. A received return gets its own receipt once the sale's receipt is accepted. Nothing needs a button.
- Receipts can't be cancelled at the tax authority. A return is the way to take one back.
- When a receipt isn't accepted, someone corrects the cause and sends it again from the invoice's or the order's page. "Receipt problems" on the Invoices page lists these and the ones that were never sent.
- Only deliveries of the last three days are sent without a button. Older ones since the switch was turned on are listed under "Receipt problems".
- The invoice's page shows the QR code of an accepted receipt, and the customer's order on the storefront links to it.
- The receipts of a point of sale form a chain: each has a hash of its content and names the one before it. `ReceiptFlow` keeps that order, so receipts must never be created another way.

Before the first receipt, register this system on the e-invoicing portal as a point of sale of the branch that the orders leave from, and activate it. Then store what the portal gives:

```sh
dotnet user-secrets set "ElectronicInvoicing:PointOfSale:SerialNumber" "..." --project src/BookStore.Web
dotnet user-secrets set "ElectronicInvoicing:PointOfSale:ClientId" "..." --project src/BookStore.Web
dotnet user-secrets set "ElectronicInvoicing:PointOfSale:ClientSecret" "..." --project src/BookStore.Web
dotnet user-secrets set "ElectronicInvoicing:PointOfSale:PreSharedKey" "..." --project src/BookStore.Web
```

`OsVersion` and `ModelFramework` in the same section must match the registration. Receipts need no e-seal. `IsProduction` applies to them too. Before you set it to `true`, turn the receipts off and on again under Tax and e-invoicing, or the sales that you tried out in the last three days are sent for real.

Not covered: debit notes, and VAT on purchases.

## Staff accounts and roles

Admin and the API need a staff account. In Development, sign in to Admin as `admin@bookstore.local` with the password `first-sign-in`, and choose your own password. Then add the others on the Staff page. Each gets a temporary password that they must replace when they first sign in.

A person can have several roles. Everyone can read the catalogue, customers, orders, shipments, returns, inventory, purchase orders and exchange rates.

| Role | Can also |
| --- | --- |
| Administrator | Do everything, see the activity log, and manage staff accounts |
| Manager | Do everything except manage staff accounts |
| CatalogEditor | Change books, categories, publishers and series |
| Sales | Change customers and orders, open and cancel returns, see invoices |
| Warehouse | Change the inventory, order from publishers, prepare and send shipments, receive returns |
| Accountant | See invoices and the sales report, record payments and refunds, set exchange rates, set publishers' terms and record payouts, change the tax settings, send e-invoices and e-receipts |

- To change what a role can do, edit `StaffRole` in `BookStore.UseCases/Staff`. Endpoints and pages ask for a permission, never for a role. A new role also needs a migration, a name in Admin's `Names.StaffRoles` and its texts.
- Every API endpoint needs a staff account, except `POST /Auth/SignIn` and those under `/Shop`. Signing in returns a token to send as `Authorization: Bearer <token>`.
- Sessions are kept in the database and end after 12 hours without use, or after 7 days. Turning an account off or changing its roles works at once.
- Five wrong passwords lock an account for 15 minutes. There is no reset by email: an administrator gives a new temporary password, so have at least two administrators.

To start with your own administrator in Development, store the account on your computer, outside the repository, before the first run. The password needs at least 10 characters:

```sh
dotnet user-secrets set "FirstAdministrator:Email" "you@example.com" --project src/BookStore.Web
dotnet user-secrets set "FirstAdministrator:Password" "a-long-first-password" --project src/BookStore.Web
```

**Outside Development**, set `FirstAdministrator:Email` and `FirstAdministrator:Password` as secrets for the first start. They are used only while no account exists. Serve Admin over HTTPS, because its cookie needs it. If Admin runs in a container or on several servers, also [keep its data protection keys](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview), or a restart signs everyone out.

## Activity log

Admin's Activity log shows what each member of staff did and when, with the old and new values of prices, stock, terms and settings. Filter it by person, subject and period, or search for a number or name: an order's number also finds its shipments and returns. Administrators and Managers can see it (`activity.view`).

- An entry is saved together with the change it describes, so there is never one without the other. Refused actions leave no entry.
- Entries are only ever added. Neither Admin nor the API can change or delete them, and nothing deletes old ones.
- Passwords never get into it. For a customer's phone, email, address and tax details, it shows that they changed, but not the values.
- Not logged: signing in and out, what customers do on the storefront, and what the system does by itself, such as sending e-receipts.

A new command for staff needs a line in `StaffAction` in `BookStore.Infrastructure/Activity`, and a text in Admin's resources. A test fails until it has both. For a new field, add a line to `ActivityFields`.

## The template's sample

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
