using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ardalis.Result;
using BookStore.Core;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Calls the tax authority's API as the company's system.
/// https://sdk.invoicing.eta.gov.eg/einvoicingapi/
/// </summary>
internal class EtaClient(IHttpClientFactory httpClients, IOptions<EtaOptions> options, TimeProvider clock,
  ILogger<EtaClient> logger)
{
  public const string HttpClientName = "eta";

  protected EtaOptions Options { get; } = options.Value;
  protected ILogger Logger { get; } = logger;
  private readonly SemaphoreSlim _signIn = new(1, 1);
  private string? _token;
  private DateTimeOffset _tokenExpires;

  /// <summary>Sends documents. They may arrive even when no answer does.</summary>
  public async Task<SendOutcome> SubmitAsync(string path, string json, CancellationToken ct)
  {
    EtaResponse response;
    try
    {
      response = await SendAsync(HttpMethod.Post, path,
        new StringContent(json, Encoding.UTF8, "application/json"), ct);
    }
    catch (EtaSignInException ex)
    {
      Logger.LogError(ex, "Signing in to the tax authority failed");
      return new SendOutcome.Refused(ex.Message);
    }
    catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException || IsTimeout(ex))
    {
      Logger.LogError(ex, "The tax authority didn't answer");
      return new SendOutcome.Unknown();
    }

    if (response.IsSuccess)
    {
      if (EtaJson.Items(response.Json, "acceptedDocuments").FirstOrDefault()
        is { ValueKind: JsonValueKind.Object } accepted
        && EtaJson.Text(accepted, "uuid") is { Length: > 0 } uuid)
      {
        // Invoices get a submissionId, and receipts a submissionUUID.
        var submission = EtaJson.Text(response.Json, "submissionId") ?? EtaJson.Text(response.Json, "submissionUUID");
        return new SendOutcome.Received(new ReceivedDocument(uuid, EtaJson.Text(accepted, "longId"), submission));
      }

      if (EtaJson.Items(response.Json, "rejectedDocuments").FirstOrDefault()
        is { ValueKind: JsonValueKind.Object } rejected)
      {
        return new SendOutcome.Refused(EtaJson.ErrorOf(rejected));
      }
    }

    // 422 means that the same content arrived a few minutes ago, so an earlier attempt did get through.
    if (response.Status is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError
      and not HttpStatusCode.RequestTimeout and not HttpStatusCode.UnprocessableEntity)
    {
      return new SendOutcome.Refused($"{(int)response.Status}: {EtaJson.ErrorOf(response.Json)}");
    }

    Logger.LogError("The tax authority answered a submission with {Status}: {Body}", response.Status, response.Body);
    return new SendOutcome.Unknown();
  }

  /// <summary>For calls that can safely be repeated, so no answer is only a reason to try again later.</summary>
  public async Task<Result<EtaResponse>> AskAsync(HttpMethod method, string path, string? json, CancellationToken ct)
  {
    try
    {
      var content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json");
      return await SendAsync(method, path, content, ct);
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      Logger.LogError(ex, "A call to the tax authority failed: {Path}", path);
      return NoAnswer();
    }
  }

  public static Result NoAnswer() =>
    BusinessRule.Broken("einvoice.unavailable", "The tax authority gave no usable answer. Try again later.");

  // The resilience handler has its own timeout exception, which this project doesn't know.
  private static bool IsTimeout(Exception ex) => ex.GetType().Name is "TimeoutRejectedException" or "BrokenCircuitException";

  /// <exception cref="EtaSignInException">The credentials were refused, or the sign-in service didn't answer.</exception>
  private async Task<EtaResponse> SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken ct)
  {
    var token = await GetTokenAsync(ct);
    using var request = new HttpRequestMessage(method, new Uri(Options.ApiUrl, path)) { Content = content };
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
    if (response.StatusCode == HttpStatusCode.Unauthorized) _token = null;
    return new EtaResponse(response.StatusCode, await response.Content.ReadAsStringAsync(ct));
  }

  /// <summary>Adds the credentials to a request for a token.</summary>
  protected virtual void AddCredentials(HttpRequestMessage request)
  {
    request.Content = new FormUrlEncodedContent(
      new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
    request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
      Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Options.ClientId}:{Options.ClientSecret}")));
  }

  protected async Task<string> GetTokenAsync(CancellationToken ct)
  {
    await _signIn.WaitAsync(ct);
    try
    {
      if (_token is not null && clock.GetUtcNow() < _tokenExpires) return _token;

      using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Options.IdentityUrl, "/connect/token"));
      AddCredentials(request);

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
