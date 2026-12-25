using BookStore.Admin.Api;
using BookStore.Admin.Components.Pages.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Endpoints;

namespace BookStore.Admin.Auth;

public static class StaffSignIn
{
  public const string SignInPath = "/sign-in";

  public static IServiceCollection AddStaffSignIn(this IServiceCollection services)
  {
    services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
    {
      options.Cookie.Name = "BookStore.Admin";
      options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
      options.LoginPath = SignInPath;
      options.AccessDeniedPath = "/access-denied";

      // The API decides when a session ends. The cookie only has to live at least as long.
      options.ExpireTimeSpan = TimeSpan.FromDays(7);
      options.Events.OnValidatePrincipal = CheckSessionAsync;
    });

    var authorization = services.AddAuthorizationBuilder();
    foreach (var permission in Permission.All)
    {
      authorization.AddPolicy(permission, policy => policy.RequireClaim(StaffPrincipal.PermissionClaim, permission));
    }

    services.AddCascadingAuthenticationState();
    return services;
  }

  /// <summary>Sends people with a temporary password to the page where they choose their own.</summary>
  public static IApplicationBuilder UsePasswordChange(this IApplicationBuilder app) => app.Use((context, next) =>
  {
    if (context.User.MustChangePassword && GetPage(context) is { } page && page != typeof(ChangePassword))
    {
      context.Response.Redirect(ChangePassword.Path);
      return Task.CompletedTask;
    }

    return next(context);
  });

  public static void MapSignOut(this IEndpointRouteBuilder app) =>
    // Reading the form makes ASP.NET Core check its antiforgery token.
    app.MapPost("/sign-out", async (IFormCollection _, HttpContext context, AuthApi api) =>
    {
      try
      {
        if (context.User.SessionToken is { } token) await api.SignOutAsync(token);
      }
      catch (ApiException ex)
      {
        context.RequestServices.GetRequiredService<ILogger<AuthApi>>()
          .LogWarning(ex, "The API session was not ended. It will expire by itself.");
      }

      await context.SignOutAsync();
      return Results.LocalRedirect(SignInPath);
    });

  // Runs when a page is opened, so changed roles and ended sessions show at the next page load. The API checks
  // every call by itself, so a page that stays open can't do more than the person may.
  private static async Task CheckSessionAsync(CookieValidatePrincipalContext context)
  {
    if (GetPage(context.HttpContext) is null) return;

    var token = context.Principal?.SessionToken;
    try
    {
      if (token is null) throw new ApiException(ApiException.SignedOut);

      var staff = await context.HttpContext.RequestServices.GetRequiredService<AuthApi>()
        .GetSessionAsync(token, context.HttpContext.RequestAborted);
      context.ReplacePrincipal(StaffPrincipal.Create(token, staff));
      context.ShouldRenew = true;
    }
    catch (ApiException ex) when (ex.Code == ApiException.SignedOut)
    {
      context.RejectPrincipal();
      await context.HttpContext.SignOutAsync();
    }
    catch (ApiException)
    {
      // The API is down. The page opens and says so.
    }
  }

  private static Type? GetPage(HttpContext context) =>
    context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>()?.Type;
}
