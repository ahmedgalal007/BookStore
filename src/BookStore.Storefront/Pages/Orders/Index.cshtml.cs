using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookStore.Storefront.Pages.Orders;

[Authorize]
public class IndexModel(ShopApi api) : PageModel
{
  public PagedList<OrderSummary> Orders { get; private set; } = null!;

  public async Task OnGetAsync([FromQuery(Name = "p")] int pageNumber = 1) =>
    Orders = await api.ListOrdersAsync(Math.Clamp(pageNumber, 1, 100_000), 20);
}
