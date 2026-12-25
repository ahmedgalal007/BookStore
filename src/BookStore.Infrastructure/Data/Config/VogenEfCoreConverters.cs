using BookStore.Core.BookAggregate;
using BookStore.Core.ContributorAggregate;
using BookStore.Core.CurrencyAggregate;
using BookStore.Core.CustomerAggregate;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.Core.InvoiceAggregate;
using BookStore.Core.OrderAggregate;
using BookStore.Core.PublisherAggregate;
using BookStore.Core.ShipmentAggregate;
using BookStore.Core.TaxAggregate;
using Vogen;

namespace BookStore.Infrastructure.Data.Config;

[EfCoreConverter<ContributorId>]
[EfCoreConverter<ContributorName>]
[EfCoreConverter<ExchangeRateId>]
[EfCoreConverter<PublisherId>]
[EfCoreConverter<BookSeriesId>]
[EfCoreConverter<BookId>]
[EfCoreConverter<CustomerId>]
[EfCoreConverter<OrderId>]
[EfCoreConverter<InvoiceId>]
[EfCoreConverter<ShipmentId>]
[EfCoreConverter<TaxProfileId>]
[EfCoreConverter<ElectronicInvoiceId>]
internal partial class VogenEfCoreConverters;
