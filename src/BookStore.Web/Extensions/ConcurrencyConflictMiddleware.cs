namespace BookStore.Web.Extensions;

/// <summary>
/// Answers 409 when someone else changed the same record first. Nothing was saved, so the client can
/// reload and try again.
/// </summary>
public class ConcurrencyConflictMiddleware(RequestDelegate next)
{
  public async Task InvokeAsync(HttpContext context)
  {
    try
    {
      await next(context);
    }
    catch (DbUpdateConcurrencyException) when (!context.Response.HasStarted)
    {
      await ApiProblem.Create(StatusCodes.Status409Conflict, "concurrency",
        "Someone else changed this record at the same time. Reload it and try again.").ExecuteAsync(context);
    }
  }
}
