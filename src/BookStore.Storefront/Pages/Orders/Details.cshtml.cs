using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Orders;

[Authorize]
public class DetailsModel(ShopApi api, IStringLocalizer<SharedResource> l) : ShopPage(l)
{
  public Order Order { get; private set; } = null!;

  public async Task OnGetAsync(int id) => Order = await api.GetOrderAsync(id);

  public async Task<IActionResult> OnPostCancelAsync(int id)
  {
    if (await TryAsync(() => api.CancelOrderAsync(id)))
    {
      Message = L["OrderCancelled"];
      return RedirectToPage(new { id });
    }

    Order = await api.GetOrderAsync(id);
    return Page();
  }
}
