namespace BookStore.UseCases.Payouts;

/// <param name="PublisherId">The publisher.</param>
/// <param name="PublisherName">Its name.</param>
/// <param name="Currency">The currency of the amounts.</param>
/// <param name="Earned">The publisher's share of all sales, without returned copies.</param>
/// <param name="Paid">All payouts, without cancelled ones.</param>
/// <param name="Balance">What is still owed. Negative when copies were returned after they were paid for.</param>
/// <param name="Due">The part of the balance whose payment day has come.</param>
public record PublisherBalanceDto(
  int PublisherId,
  string PublisherName,
  string Currency,
  decimal Earned,
  decimal Paid,
  decimal Balance,
  decimal Due);

public record PayoutTermsDto(decimal SharePercent, string ShareBasis, int PaymentDays);

/// <summary>A publisher's account between two days, both included.</summary>
/// <param name="Publisher">What the publisher is owed now, whatever the period.</param>
/// <param name="Terms">The terms of new sales.</param>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
/// <param name="OpeningBalance">What was owed before the first day.</param>
/// <param name="Sold">The share of the period's sales.</param>
/// <param name="Returned">The share of the copies returned in the period.</param>
/// <param name="Paid">The payouts of the period, without cancelled ones.</param>
/// <param name="ClosingBalance">What was owed at the end of the last day.</param>
/// <param name="Books">The period's sales and returns by book.</param>
/// <param name="Payouts">The payouts of the period, newest first, with cancelled ones.</param>
public record PublisherStatementDto(
  PublisherBalanceDto Publisher,
  PayoutTermsDto Terms,
  DateOnly From,
  DateOnly To,
  decimal OpeningBalance,
  decimal Sold,
  decimal Returned,
  decimal Paid,
  decimal ClosingBalance,
  IReadOnlyList<StatementBookDto> Books,
  IReadOnlyList<PayoutDto> Payouts);

/// <param name="BookId">The book.</param>
/// <param name="Title">Its title.</param>
/// <param name="CopiesSold">Copies on the period's invoices.</param>
/// <param name="CopiesReturned">Copies that came back in the period.</param>
/// <param name="Amount">The publisher's share, less returned copies.</param>
public record StatementBookDto(int BookId, string Title, int CopiesSold, int CopiesReturned, decimal Amount);

public record PayoutDto(int Id, decimal Amount, string Method, string? Reference, DateOnly PaidOn, bool IsCancelled);
