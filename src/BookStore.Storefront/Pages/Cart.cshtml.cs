using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages;

public class CartModel(ShopApi api, Cart cart, CurrencyChoice currency, IStringLocalizer<SharedResource> l)
  : ShopPage(l)
{
  /// <summary>Null when the cart is empty.</summary>
  public Quote? Quote { get; private set; }

  public async Task OnGetAsync()
  {
    if (cart.Items.Count > 0) Quote = await api.GetQuoteAsync(await currency.GetAsync(), cart.Items);
  }

  public IActionResult OnPostAdd(int bookId, string? returnUrl, int quantity = 1)
  {
    if (bookId < 1) return BadRequest();

    if (cart.Add(bookId, quantity)) Message = L["AddedToCart"];
    else Warning = L["CartIsFull", Cart.MaxBooks];
    return RedirectToLocal(returnUrl);
  }

  public IActionResult OnPostUpdate(int bookId, int? quantity)
  {
    // An emptied field changes nothing, because deleting the line would be a surprise.
    if (quantity is not null) cart.SetQuantity(bookId, quantity.Value);
    return RedirectToPage();
  }
}
