using BookStore.Core.ContributorAggregate;
using Vogen;

namespace BookStore.Infrastructure.Data.Config;

[EfCoreConverter<ContributorId>]
[EfCoreConverter<ContributorName>]
internal partial class VogenEfCoreConverters;
