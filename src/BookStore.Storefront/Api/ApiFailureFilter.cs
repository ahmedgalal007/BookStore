using BookStore.Storefront.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BookStore.Storefront.Api;

/// <summary>Answers a failed API call that the page didn't handle: sign in again, not found, or try again later.</summary>
public class ApiFailureFilter(ILogger<ApiFailureFilter> logger) : IAsyncExceptionFilter
{
  public async Task OnExceptionAsync(ExceptionContext context)
  {
    if (context.Exception is not ApiException failure) return;

    switch (failure.Code)
    {
      case ApiException.SignedOut:
        await context.HttpContext.SignOutAsync();
        var request = context.HttpContext.Request;
        context.Result = new RedirectToPageResult("/Account/SignIn",
          new { returnUrl = HttpMethods.IsGet(request.Method) ? $"{request.Path}{request.QueryString}" : request.Path.ToString() });
        break;
      case ApiException.NotFound:
        context.Result = new NotFoundResult();
        break;
      default:
        logger.LogError(failure, "The page could not be shown because an API call failed");
        context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
        break;
    }

    context.ExceptionHandled = true;
  }
}
