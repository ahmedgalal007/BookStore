using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace BookStore.Storefront.Pages;

/// <summary>What the pages share: messages that survive a redirect, and translated API errors.</summary>
public abstract class ShopPage(IStringLocalizer<SharedResource> l) : PageModel
{
  protected IStringLocalizer<SharedResource> L => l;

  /// <summary>The layout shows it once, on the next page.</summary>
  [TempData]
  public string? Message { get; set; }

  /// <summary>Like <see cref="Message"/>, for something that went wrong.</summary>
  [TempData]
  public string? Warning { get; set; }

  /// <summary>Runs an API call from a form. On failure the form can be shown again with the error.</summary>
  protected async Task<bool> TryAsync(Func<Task> call)
  {
    try
    {
      await call();
      return true;
    }
    catch (ApiException ex) when (ex.Code is not (ApiException.SignedOut or ApiException.NotFound))
    {
      ModelState.AddModelError(string.Empty, l[$"Error_{ex.Code}"]);
      return false;
    }
  }

  protected IActionResult RedirectToLocal(string? url) => LocalRedirect(Url.IsLocalUrl(url) ? url : "/");
}
