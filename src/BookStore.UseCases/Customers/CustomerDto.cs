using BookStore.UseCases.Tax;

namespace BookStore.UseCases.Customers;

public record CustomerDto(
  int Id,
  string Name,
  string Type,
  string? Phone,
  string? Email,
  string? Address,
  decimal DiscountPercent,
  CustomerTaxDetailsDto? TaxDetails = null);
