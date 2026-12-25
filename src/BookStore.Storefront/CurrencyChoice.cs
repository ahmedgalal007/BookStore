using BookStore.Storefront.Api;
using Microsoft.Extensions.Caching.Memory;

namespace BookStore.Storefront;

/// <summary>The currency that the visitor sees prices in, kept in a cookie. EGP until they choose another.</summary>
public class CurrencyChoice(ShopApi api, IMemoryCache cache, IHttpContextAccessor accessor)
{
  private const string Default = "EGP";
  private const string CookieName = "BookStore.Currency";

  public async Task<IReadOnlyList<string>> ListAsync()
  {
    if (cache.TryGetValue(CookieName, out List<string>? currencies)) return currencies!;

    try
    {
      return cache.Set(CookieName, await api.ListCurrenciesAsync(), TimeSpan.FromMinutes(1));
    }
    catch (ApiException)
    {
      // The page itself reports that the API is down.
      return [Default];
    }
  }

  /// <summary>The distributor may have removed the rate of the chosen currency, so it is checked again.</summary>
  public async Task<string> GetAsync()
  {
    var chosen = accessor.HttpContext?.Request.Cookies[CookieName];
    return chosen is not null && (await ListAsync()).Contains(chosen) ? chosen : Default;
  }

  public static void MapSwitch(IEndpointRouteBuilder app) =>
    app.MapGet("/currency", async (string currency, string? returnUrl, HttpContext context, CurrencyChoice choice) =>
    {
      if ((await choice.ListAsync()).Contains(currency))
      {
        context.Response.Cookies.Append(CookieName, currency, new CookieOptions
        {
          MaxAge = TimeSpan.FromDays(365),
          HttpOnly = true,
          Secure = true,
          SameSite = SameSiteMode.Lax,
          IsEssential = true
        });
      }

      return Results.LocalRedirect(LocalizationExtensions.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    });
}
