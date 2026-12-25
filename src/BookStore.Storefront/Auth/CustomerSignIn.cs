using System.Security.Claims;
using BookStore.Storefront.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BookStore.Storefront.Auth;

/// <summary>
/// Keeps the signed-in customer's name and API session token in an encrypted cookie. The API decides when the
/// session ends. Pages then send the customer to sign in again (see <see cref="ApiFailureFilter"/>).
/// </summary>
public static class CustomerSignIn
{
  private const string TokenClaim = "session_token";

  public static IServiceCollection AddCustomerSignIn(this IServiceCollection services)
  {
    services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
    {
      options.Cookie.Name = "BookStore.Storefront";
      options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
      options.LoginPath = "/account/sign-in";

      // At least as long as the API's session can last without use.
      options.ExpireTimeSpan = TimeSpan.FromDays(30);
      options.SlidingExpiration = true;
    });
    return services;
  }

  public static Task SignInCustomerAsync(this HttpContext context, string token, string name) =>
    context.SignInAsync(
      new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, name), new Claim(TokenClaim, token)],
        CookieAuthenticationDefaults.AuthenticationScheme)),
      new AuthenticationProperties { IsPersistent = true });

  extension(ClaimsPrincipal user)
  {
    public string? SessionToken => user.FindFirstValue(TokenClaim);
  }
}
