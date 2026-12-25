using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Account;

public class ForgotPasswordModel(ShopApi api, IStringLocalizer<SharedResource> l) : ShopPage(l)
{
  [BindProperty] public EmailInput Input { get; set; } = new();

  public bool IsSent { get; private set; }

  public async Task OnPostAsync() =>
    IsSent = ModelState.IsValid && await TryAsync(() => api.ForgotPasswordAsync(Input.Email));
}
