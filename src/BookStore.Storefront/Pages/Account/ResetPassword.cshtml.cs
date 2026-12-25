using System.ComponentModel.DataAnnotations;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Account;

/// <summary>Opened from the link in the email.</summary>
public class ResetPasswordModel(ShopApi api, IStringLocalizer<SharedResource> l) : ShopPage(l)
{
  [BindProperty(SupportsGet = true)] public string? Token { get; set; }

  [BindProperty, Display(Name = "NewPassword"), Required(ErrorMessage = "Validation_Required"), NewPassword]
  public string NewPassword { get; set; } = "";

  public async Task<IActionResult> OnPostAsync()
  {
    if (!ModelState.IsValid || !await TryAsync(() => api.ResetPasswordAsync(Token ?? "", NewPassword))) return Page();

    Message = L["PasswordChangedSignIn"];
    return RedirectToPage("/Account/SignIn");
  }
}
