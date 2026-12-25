using System.ComponentModel.DataAnnotations;
using BookStore.Storefront.Api;
using BookStore.Storefront.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Account;

public class SignInModel(ShopApi api, IStringLocalizer<SharedResource> l) : ShopPage(l)
{
  [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
  [BindProperty] public SignInInput Input { get; set; } = new();

  public async Task<IActionResult> OnPostAsync()
  {
    SignedIn? signedIn = null;
    if (!ModelState.IsValid || !await TryAsync(async () => signedIn = await api.SignInAsync(Input.Email, Input.Password)))
    {
      return Page();
    }

    await HttpContext.SignInCustomerAsync(signedIn!.Token, signedIn.Name);
    return RedirectToLocal(ReturnUrl);
  }

  public class SignInInput : EmailInput
  {
    [Display(Name = "Password"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(128, ErrorMessage = "Validation_TooLong")]
    public string Password { get; set; } = "";
  }
}
