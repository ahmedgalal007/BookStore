using BookStore.Core.BookAggregate;

namespace BookStore.Core.CustomerReturnAggregate;

/// <summary>What came back of one book. Copies that the distributor doesn't accept are in neither number.</summary>
/// <param name="BookId">The book.</param>
/// <param name="Restocked">Copies that can be sold again.</param>
/// <param name="Damaged">Copies that are credited but can't be sold again.</param>
public record ReceivedCopies(BookId BookId, int Restocked, int Damaged);
