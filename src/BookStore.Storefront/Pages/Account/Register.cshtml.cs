using System.ComponentModel.DataAnnotations;
using BookStore.Storefront.Api;
using BookStore.Storefront.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Account;

public class RegisterModel(ShopApi api, IStringLocalizer<SharedResource> l) : ShopPage(l)
{
  public static readonly string[] CustomerTypes = ["Individual", "Bookstore", "Library"];

  [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
  [BindProperty] public RegisterInput Input { get; set; } = new();

  public async Task<IActionResult> OnPostAsync()
  {
    SignedIn? signedIn = null;
    if (!ModelState.IsValid || !await TryAsync(async () => signedIn = await api.RegisterAsync(Input.Name, Input.Type,
      Input.Email, Input.Phone, Input.Password)))
    {
      return Page();
    }

    await HttpContext.SignInCustomerAsync(signedIn!.Token, signedIn.Name);
    return RedirectToLocal(ReturnUrl);
  }

  public class RegisterInput : EmailInput
  {
    [Display(Name = "CustomerType"), Required(ErrorMessage = "Validation_Required")]
    public string Type { get; set; } = CustomerTypes[0];

    [Display(Name = "Name"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(200, ErrorMessage = "Validation_TooLong")]
    public string Name { get; set; } = "";

    [Display(Name = "Phone"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(30, ErrorMessage = "Validation_TooLong")]
    public string Phone { get; set; } = "";

    [Display(Name = "Password"), Required(ErrorMessage = "Validation_Required"), NewPassword]
    public string Password { get; set; } = "";
  }
}
