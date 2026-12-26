using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BookStore.Admin.Auth;
using Microsoft.AspNetCore.Components.Authorization;

namespace BookStore.Admin.Api;

/// <summary>Sends requests to the BookStore API. Every failure is an <see cref="ApiException"/>.</summary>
public abstract class ApiClient(HttpClient http)
{
  protected async Task<T> SendAsync<T>(HttpMethod method, string url, object? body, string? token,
    CancellationToken ct = default)
  {
    using var response = await SendRequestAsync(method, url, body, token, ct);
    return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new ApiException(ApiException.Unavailable);
  }

  protected async Task SendAsync(HttpMethod method, string url, object? body, string? token)
  {
    using var response = await SendRequestAsync(method, url, body, token, CancellationToken.None);
  }

  private async Task<HttpResponseMessage> SendRequestAsync(HttpMethod method, string url, object? body, string? token,
    CancellationToken ct)
  {
    using var request = new HttpRequestMessage(method, url);
    if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    if (body is not null) request.Content = body as HttpContent ?? JsonContent.Create(body, body.GetType());

    HttpResponseMessage response;
    try
    {
      response = await http.SendAsync(request, ct);
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      throw new ApiException(ApiException.Unavailable, ex);
    }

    if (response.IsSuccessStatusCode) return response;

    using (response)
    {
      throw new ApiException(await ReadErrorCodeAsync(response, ct));
    }
  }

  private static async Task<string> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken ct)
  {
    if (response.StatusCode == HttpStatusCode.Unauthorized) return ApiException.SignedOut;
    if (response.StatusCode == HttpStatusCode.Forbidden) return ApiException.Forbidden;
    if (response.StatusCode == HttpStatusCode.NotFound) return ApiException.NotFound;
    if ((int)response.StatusCode >= 500) return ApiException.Unavailable;

    try
    {
      var problem = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
      if (problem.TryGetProperty("code", out var code)) return code.GetString() ?? ApiException.InvalidInput;
    }
    catch (JsonException)
    {
      // Not a problem document, so there is no code to translate.
    }

    return ApiException.InvalidInput;
  }
}

/// <summary>Sends requests as the person who is signed in to Admin.</summary>
public abstract class StaffApiClient(HttpClient http, AuthenticationStateProvider authentication) : ApiClient(http)
{
  protected async Task<T> GetAsync<T>(string url, CancellationToken ct) =>
    await SendAsync<T>(HttpMethod.Get, url, null, await GetTokenAsync(), ct);

  protected async Task<int> CreateAsync(string url, object body) =>
    (await SendAsync<CreatedItem>(HttpMethod.Post, url, body, await GetTokenAsync())).Id;

  protected async Task SendAsync(HttpMethod method, string url, object? body = null) =>
    await SendAsync(method, url, body, await GetTokenAsync());

#pragma warning disable BL0013 // It is asked again for every request and never kept, so it can't be stale.
  private async Task<string?> GetTokenAsync() =>
    (await authentication.GetAuthenticationStateAsync()).User.SessionToken;
#pragma warning restore BL0013
}

/// <summary>The code has a translation in the resources, as "Error_" and the code.</summary>
public class ApiException(string code, Exception? inner = null) : Exception($"The API call failed: {code}", inner)
{
  public const string Unavailable = "unavailable";
  public const string NotFound = "not_found";
  public const string SignedOut = "signed_out";
  public const string Forbidden = "forbidden";
  public const string InvalidInput = "invalid_input";

  public string Code { get; } = code;
}
