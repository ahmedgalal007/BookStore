using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Calls the tax authority's API as the company's system.
/// https://sdk.invoicing.eta.gov.eg/einvoicingapi/
/// </summary>
internal class EtaClient(IHttpClientFactory httpClients, IOptions<EtaOptions> options, TimeProvider clock)
{
  public const string HttpClientName = "eta";

  private readonly EtaOptions _options = options.Value;
  private readonly SemaphoreSlim _signIn = new(1, 1);
  private string? _token;
  private DateTimeOffset _tokenExpires;

  /// <exception cref="EtaSignInException">The credentials were refused, or the sign-in service didn't answer.</exception>
  public async Task<EtaResponse> SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken ct)
  {
    var token = await GetTokenAsync(ct);
    using var request = new HttpRequestMessage(method, new Uri(_options.ApiUrl, path)) { Content = content };
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
    if (response.StatusCode == HttpStatusCode.Unauthorized) _token = null;
    return new EtaResponse(response.StatusCode, await response.Content.ReadAsStringAsync(ct));
  }

  private async Task<string> GetTokenAsync(CancellationToken ct)
  {
    await _signIn.WaitAsync(ct);
    try
    {
      if (_token is not null && clock.GetUtcNow() < _tokenExpires) return _token;

      var credentials = Convert.ToBase64String(
        Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));
      using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_options.IdentityUrl, "/connect/token"))
      {
        Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" })
      };
      request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

      using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
      if (!response.IsSuccessStatusCode)
      {
        throw new EtaSignInException($"The tax authority refused the sign-in with {(int)response.StatusCode}.");
      }

      var answer = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
      _token = answer.GetProperty("access_token").GetString()!;

      // A minute early, so that it doesn't end on the way.
      _tokenExpires = clock.GetUtcNow().AddSeconds(answer.GetProperty("expires_in").GetInt32() - 60);
      return _token;
    }
    catch (Exception ex) when (ex is not EtaSignInException && !ct.IsCancellationRequested)
    {
      throw new EtaSignInException("The tax authority's sign-in service didn't answer.", ex);
    }
    finally
    {
      _signIn.Release();
    }
  }
}

internal record EtaResponse(HttpStatusCode Status, string Body)
{
  public bool IsSuccess => (int)Status is >= 200 and < 300;

  /// <summary>The body as JSON, or an undefined element when it is something else, such as a proxy's error page.</summary>
  public JsonElement Json
  {
    get
    {
      try
      {
        return JsonSerializer.Deserialize<JsonElement>(Body);
      }
      catch (JsonException)
      {
        return default;
      }
    }
  }
}

internal class EtaSignInException(string message, Exception? inner = null) : Exception(message, inner);
