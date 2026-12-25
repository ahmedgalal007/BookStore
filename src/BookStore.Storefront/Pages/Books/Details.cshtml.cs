using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookStore.Storefront.Pages.Books;

public class DetailsModel(ShopApi api, CurrencyChoice currency) : PageModel
{
  public Book Book { get; private set; } = null!;

  public async Task OnGetAsync(int id) => Book = await api.GetBookAsync(id, await currency.GetAsync());
}
