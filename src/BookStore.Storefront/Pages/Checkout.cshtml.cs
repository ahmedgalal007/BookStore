using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages;

// Not stored, so that going back after an order shows a new checkout and not the one that was already sent.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CheckoutModel(ShopApi api, Cart cart, CurrencyChoice currency, IStringLocalizer<SharedResource> l)
  : ShopPage(l)
{
  /// <summary>Stays the same when the form is sent again, so that one checkout never makes two orders.</summary>
  [BindProperty] public Guid CheckoutId { get; set; }

  /// <summary>The total on the page. Text, because the form's numbers would be read as Arabic ones.</summary>
  [BindProperty] public string? ExpectedTotal { get; set; }

  [BindProperty] public DeliveryInput Input { get; set; } = new();

  public Quote Quote { get; private set; } = null!;
  public string QuotedTotal => Quote.Total.ToString(CultureInfo.InvariantCulture);

  public async Task<IActionResult> OnGetAsync()
  {
    CheckoutId = Guid.NewGuid();
    var account = await api.GetAccountAsync();
    Input = new() { Phone = account.Phone ?? "", Address = account.Address ?? "" };
    return await ShowAsync();
  }

  public async Task<IActionResult> OnPostAsync()
  {
    if (!decimal.TryParse(ExpectedTotal, CultureInfo.InvariantCulture, out var total) || CheckoutId == Guid.Empty)
    {
      return BadRequest();
    }

    // Empty when the order was sent twice and the first one already emptied it.
    if (cart.Items.Count == 0) return RedirectToPage("/Orders/Index");

    var orderId = 0;
    if (!ModelState.IsValid || !await TryAsync(async () => orderId = (await api.PlaceOrderAsync(new NewOrder(CheckoutId,
      await currency.GetAsync(), Input.Phone, Input.Address, Input.Notes, total, cart.Items))).Id))
    {
      return await ShowAsync();
    }

    cart.Clear();
    Message = L["OrderPlaced"];
    return RedirectToPage("/Orders/Details", new { id = orderId });
  }

  private async Task<IActionResult> ShowAsync()
  {
    if (cart.Items.Count == 0) return RedirectToPage("/Cart");

    // The cart shows what is wrong with each book.
    Quote = await api.GetQuoteAsync(await currency.GetAsync(), cart.Items);
    return Quote.CanBeOrdered ? Page() : RedirectToPage("/Cart");
  }

  public class DeliveryInput
  {
    [Display(Name = "Phone"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(30, ErrorMessage = "Validation_TooLong")]
    public string Phone { get; set; } = "";

    [Display(Name = "Address"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(500, ErrorMessage = "Validation_TooLong")]
    public string Address { get; set; } = "";

    [Display(Name = "NotesOptional"), StringLength(1000, ErrorMessage = "Validation_TooLong")]
    public string? Notes { get; set; }
  }
}
