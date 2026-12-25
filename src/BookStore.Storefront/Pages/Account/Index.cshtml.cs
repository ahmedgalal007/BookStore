using System.ComponentModel.DataAnnotations;
using BookStore.Storefront.Api;
using BookStore.Storefront.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages.Account;

[Authorize]
public class IndexModel(ShopApi api, IStringLocalizer<SharedResource> l, ILogger<IndexModel> logger) : ShopPage(l)
{
  // The page has two forms. Each handler reads and checks only its own.
  public ContactInput Contact { get; set; } = new();
  public PasswordInput Password { get; set; } = new();
  public Api.Account Account { get; private set; } = null!;

  public async Task OnGetAsync()
  {
    Account = await api.GetAccountAsync();
    Contact = new() { Name = Account.Name, Phone = Account.Phone, Address = Account.Address };
  }

  public async Task<IActionResult> OnPostContactAsync([Bind(Prefix = nameof(Contact))] ContactInput contact)
  {
    if (!ModelState.IsValid || !await TryAsync(() => api.UpdateAccountAsync(contact.Name, contact.Phone, contact.Address)))
    {
      await OnGetAsync();
      Contact = contact;
      return Page();
    }

    await HttpContext.SignInCustomerAsync(User.SessionToken!, contact.Name.Trim());
    Message = L["Saved"];
    return RedirectToPage();
  }

  public async Task<IActionResult> OnPostPasswordAsync([Bind(Prefix = nameof(Password))] PasswordInput password)
  {
    if (!ModelState.IsValid || !await TryAsync(() => api.ChangePasswordAsync(password.Current, password.New)))
    {
      await OnGetAsync();
      return Page();
    }

    Message = L["PasswordChanged"];
    return RedirectToPage();
  }

  public async Task<IActionResult> OnPostSignOutAsync()
  {
    try
    {
      await api.SignOutAsync();
    }
    catch (ApiException ex)
    {
      logger.LogWarning(ex, "The API session was not ended. It will expire by itself.");
    }

    await HttpContext.SignOutAsync();
    return RedirectToPage("/Index");
  }

  public class ContactInput
  {
    [Display(Name = "Name"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(200, ErrorMessage = "Validation_TooLong")]
    public string Name { get; set; } = "";

    [Display(Name = "Phone"), StringLength(30, ErrorMessage = "Validation_TooLong")]
    public string? Phone { get; set; }

    [Display(Name = "Address"), StringLength(500, ErrorMessage = "Validation_TooLong")]
    public string? Address { get; set; }
  }

  public class PasswordInput
  {
    [Display(Name = "CurrentPassword"), Required(ErrorMessage = "Validation_Required")]
    [StringLength(128, ErrorMessage = "Validation_TooLong")]
    public string Current { get; set; } = "";

    [Display(Name = "NewPassword"), Required(ErrorMessage = "Validation_Required"), NewPassword]
    public string New { get; set; } = "";
  }
}
