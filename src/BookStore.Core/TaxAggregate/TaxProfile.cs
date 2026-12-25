using BookStore.Core.CustomerAggregate;

namespace BookStore.Core.TaxAggregate;

/// <summary>The company's own tax details, as registered with the Egyptian Tax Authority. There is only one.</summary>
public class TaxProfile : EntityBase<TaxProfile, TaxProfileId>, IAggregateRoot
{
  public const int CompanyNameMaxLength = 200;
  public const int CodeMaxLength = 10;
  public const decimal DefaultStandardRate = 14;

  /// <summary>
  /// The tax authority's published limit for e-receipts of versions 1.0 and 1.1. It publishes none for
  /// e-invoices, so the company can change it.
  /// </summary>
  public const decimal DefaultNationalIdThreshold = 50_000;

  public static readonly TaxProfileId OnlyId = TaxProfileId.From(1);

  /// <summary>False until the company registers for VAT. Nothing is taxed before that.</summary>
  public bool ChargesVat { get; private set; }
  public decimal StandardRate { get; private set; } = DefaultStandardRate;

  /// <summary>
  /// The law counts transport as part of the price of the goods (article 10), and books are exempt, so
  /// shipping isn't taxed unless the company says so.
  /// </summary>
  public bool IsShippingVatable { get; private set; }

  public string CompanyName { get; private set; } = "";
  public string RegistrationNumber { get; private set; } = "";

  /// <summary>The number of the branch that sells. The head office is 0.</summary>
  public string BranchId { get; private set; } = "0";
  public string ActivityCode { get; private set; } = "";
  public PostalAddress Address { get; private set; } = PostalAddress.From(null, null, null, null);

  /// <summary>For books that have no code of their own.</summary>
  public string BookItemCode { get; private set; } = "";
  public string ShippingItemCode { get; private set; } = "";

  /// <summary>In EGP. From this invoice total on, a person must give a national ID.</summary>
  public decimal NationalIdThreshold { get; private set; } = DefaultNationalIdThreshold;

  /// <summary>
  /// Since when sales to persons get an e-receipt, or null when they don't. The tax authority names the companies
  /// that must do so. Sales delivered before this moment are not sent by themselves.
  /// </summary>
  public DateTime? ReceiptsSinceUtc { get; private set; }
  public bool IssuesReceipts => ReceiptsSinceUtc is not null;

  public TaxProfile() => Id = OnlyId;

  /// <summary>True when the company's side of an e-invoice can be filled in.</summary>
  public bool CanIssueElectronicInvoices =>
    CompanyName.Length > 0 && RegistrationNumber.Length > 0 && BranchId.Length > 0 && ActivityCode.Length > 0
    && Address.IsComplete;

  public void SetVat(bool chargesVat, decimal standardRate, bool isShippingVatable)
  {
    ChargesVat = chargesVat;
    StandardRate = Guard.Against.OutOfRange(standardRate, nameof(standardRate), 0, 100);
    IsShippingVatable = isShippingVatable;
  }

  public Result SetCompany(string? name, string? registrationNumber, string? branchId, string? activityCode,
    PostalAddress address)
  {
    var number = registrationNumber?.Trim() ?? "";
    if (number.Length > 0 && !TaxNumber.IsRegistrationNumber(number)) return TaxErrors.WrongRegistrationNumber();

    CompanyName = Guard.Against.StringTooLong(name?.Trim() ?? "", CompanyNameMaxLength);
    RegistrationNumber = number;
    BranchId = Guard.Against.StringTooLong(branchId?.Trim() ?? "", CodeMaxLength);
    ActivityCode = Guard.Against.StringTooLong(activityCode?.Trim() ?? "", CodeMaxLength);
    Address = address;
    return Result.Success();
  }

  public Result SetElectronicInvoicing(string? bookItemCode, string? shippingItemCode, decimal nationalIdThreshold)
  {
    var bookCode = bookItemCode?.Trim() ?? "";
    var shippingCode = shippingItemCode?.Trim() ?? "";
    if ((bookCode.Length > 0 && !ItemCode.IsValid(bookCode))
      || (shippingCode.Length > 0 && !ItemCode.IsValid(shippingCode)))
    {
      return TaxErrors.WrongItemCode();
    }

    BookItemCode = bookCode;
    ShippingItemCode = shippingCode;
    NationalIdThreshold = Guard.Against.Negative(nationalIdThreshold);
    return Result.Success();
  }

  public void SetReceipts(bool issuesReceipts, DateTime nowUtc) =>
    ReceiptsSinceUtc = issuesReceipts ? ReceiptsSinceUtc ?? nowUtc : null;

  /// <param name="customer">Null for a visitor of the storefront who hasn't signed in.</param>
  public VatRules RulesFor(Customer? customer) =>
    new(ChargesVat, StandardRate, IsShippingVatable, customer?.TaxDetails?.Type == TaxpayerType.Foreigner);
}
