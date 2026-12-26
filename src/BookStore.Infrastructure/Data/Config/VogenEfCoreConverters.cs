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
using Vogen;

namespace BookStore.Infrastructure.Data.Config;

[EfCoreConverter<ContributorId>]
[EfCoreConverter<ContributorName>]
[EfCoreConverter<ExchangeRateId>]
[EfCoreConverter<CategoryId>]
[EfCoreConverter<PublisherId>]
[EfCoreConverter<BookSeriesId>]
[EfCoreConverter<BookId>]
[EfCoreConverter<BookCoverId>]
[EfCoreConverter<CustomerId>]
[EfCoreConverter<OrderId>]
[EfCoreConverter<InvoiceId>]
[EfCoreConverter<ShipmentId>]
[EfCoreConverter<TaxProfileId>]
[EfCoreConverter<ElectronicInvoiceId>]
[EfCoreConverter<ElectronicCreditNoteId>]
[EfCoreConverter<ElectronicReceiptId>]
[EfCoreConverter<CustomerReturnId>]
[EfCoreConverter<PublisherEarningId>]
[EfCoreConverter<PayoutId>]
[EfCoreConverter<PurchaseOrderId>]
internal partial class VogenEfCoreConverters;
