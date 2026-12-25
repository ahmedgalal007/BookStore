using System.Net;
using BookStore.Admin.Auth;

namespace BookStore.Admin.Api;

/// <summary>Passes the books' pictures on from the API, which browsers can't reach.</summary>
public class CoverApi(HttpClient http, ILogger<CoverApi> logger)
{
  /// <summary>Returns null when there is no such picture, or the API is down.</summary>
  public async Task<byte[]?> GetAsync(Guid id, bool isSmall, CancellationToken ct)
  {
    try
    {
      return await http.GetByteArrayAsync($"/Shop/Covers/{id}?small={(isSmall ? "true" : "false")}", ct);
    }
    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
    {
      return null;
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      logger.LogWarning(ex, "The cover {CoverId} could not be read", id);
      return null;
    }
  }
}

public static class CoverEndpoint
{
  public static void MapCovers(this IEndpointRouteBuilder app) =>
    app.MapGet("/covers/{id:guid}", async (Guid id, bool? small, HttpContext context, CoverApi api) =>
    {
      if (await api.GetAsync(id, small == true, context.RequestAborted) is not { } picture) return Results.NotFound();

      // A new picture gets a new address, so browsers never have to ask for this one again.
      context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
      return Results.Bytes(picture, "image/webp");
    }).RequireAuthorization(Permission.StoreView);
}
