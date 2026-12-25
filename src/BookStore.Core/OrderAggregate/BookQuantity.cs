using BookStore.Core.BookAggregate;

namespace BookStore.Core.OrderAggregate;

public record BookQuantity(BookId BookId, int Quantity);
