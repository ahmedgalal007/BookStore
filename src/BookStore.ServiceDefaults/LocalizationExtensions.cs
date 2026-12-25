using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.Hosting;

// Arabic-first localization shared by the Admin and Storefront apps.
public static class LocalizationExtensions
{
  public const string DefaultCulture = "ar-EG";
  private static readonly string[] SupportedCultures = [DefaultCulture, "en-US"];

  public static IServiceCollection AddBookStoreLocalization(this IServiceCollection services)
  {
    services.AddLocalization(options => options.ResourcesPath = "Resources");
    services.Configure<RequestLocalizationOptions>(options =>
    {
      options.SetDefaultCulture(DefaultCulture)
        .AddSupportedCultures(SupportedCultures)
        .AddSupportedUICultures(SupportedCultures);

      // Visitors get Arabic until they choose a language, whatever language their browser asks for.
      options.RequestCultureProviders = [new CookieRequestCultureProvider()];
    });

    return services;
  }

  public static WebApplication MapCultureSwitch(this WebApplication app)
  {
    app.MapGet("/culture/{culture}", (string culture, string? returnUrl, HttpContext context) =>
    {
      if (!SupportedCultures.Contains(culture))
      {
        return Results.NotFound();
      }

      context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
        new CookieOptions
        {
          Expires = DateTimeOffset.UtcNow.AddYears(1),
          IsEssential = true,
          SameSite = SameSiteMode.Lax
        });

      return Results.LocalRedirect(IsLocalUrl(returnUrl) ? returnUrl! : "/");
    });

    return app;
  }

  // "//host" and "/\\host" start with a slash but lead to another site.
  private static bool IsLocalUrl(string? url) =>
    url is ['/', ..] and not ['/', '/' or '\\', ..];
}
