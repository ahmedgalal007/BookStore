using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ardalis.Result;
using BookStore.Core;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;

namespace BookStore.Infrastructure.Eta;

internal class EtaTaxAuthority(EtaClient client, IOptions<EtaOptions> options, TimeProvider clock,
  ILogger<EtaTaxAuthority> logger) : ITaxAuthority
{
  // 0.9 is the same document without a check of the signature.
  private const string SignedVersion = "1.0";
  private const string UnsignedVersion = "0.9";

  private readonly EtaOptions _options = options.Value;

  public TaxAuthorityConnection Connection =>
    !_options.IsConfigured ? TaxAuthorityConnection.NotConfigured
      : _options.IsProduction ? TaxAuthorityConnection.Production
      : TaxAuthorityConnection.Test;

  public Result<string> Prepare(ElectronicInvoiceData data) =>
    Sign(EtaDocumentBuilder.Build(data, _options.HasCertificate ? SignedVersion : UnsignedVersion));

  public Result<string> PrepareCreditNote(ElectronicCreditNoteData data) =>
    Sign(EtaDocumentBuilder.BuildCreditNote(data, _options.HasCertificate ? SignedVersion : UnsignedVersion));

  private Result<string> Sign(EtaDocument document)
  {
    var json = EtaSerializer.ToJson(document);
    if (!_options.HasCertificate) return Result.Success(json);

    try
    {
      using var certificate = EtaSigner.FindCertificate(_options);
      if (certificate is null) return SigningFailed("The e-seal certificate, or its private key, wasn't found.");

      return EtaSerializer.AddSignature(json,
        EtaSigner.Sign(EtaSerializer.ToCanonicalText(json), certificate, clock.GetUtcNow()));
    }
    catch (CryptographicException ex)
    {
      logger.LogError(ex, "Signing {Number} failed", document.InternalId);
      return SigningFailed("The e-seal couldn't sign. Check the token, its PIN and its expiry date.");
    }
  }

  public async Task<SendOutcome> SendAsync(string content, CancellationToken ct)
  {
    EtaResponse response;
    try
    {
      response = await client.SendAsync(HttpMethod.Post, "/api/v1.0/documentsubmissions/",
        new StringContent($$"""{"documents":[{{content}}]}""", Encoding.UTF8, "application/json"), ct);
    }
    catch (EtaSignInException ex)
    {
      logger.LogError(ex, "Signing in to the tax authority failed");
      return new SendOutcome.Refused(ex.Message);
    }
    catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException || IsTimeout(ex))
    {
      logger.LogError(ex, "The tax authority didn't answer");
      return new SendOutcome.Unknown();
    }

    if (response.IsSuccess)
    {
      if (Items(response.Json, "acceptedDocuments").FirstOrDefault() is { ValueKind: JsonValueKind.Object } accepted
        && Text(accepted, "uuid") is { Length: > 0 } uuid)
      {
        return new SendOutcome.Received(new ReceivedDocument(uuid, Text(accepted, "longId")));
      }

      if (Items(response.Json, "rejectedDocuments").FirstOrDefault() is { ValueKind: JsonValueKind.Object } rejected)
      {
        return new SendOutcome.Refused(ErrorOf(rejected));
      }
    }

    // 422 means that the same content arrived a few minutes ago, so an earlier attempt did get through.
    if (response.Status is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError
      and not HttpStatusCode.RequestTimeout and not HttpStatusCode.UnprocessableEntity)
    {
      return new SendOutcome.Refused($"{(int)response.Status}: {ErrorOf(response.Json)}");
    }

    logger.LogError("The tax authority answered a submission with {Status}: {Body}", response.Status, response.Body);
    return new SendOutcome.Unknown();
  }

  public async Task<Result<ReceivedDocument?>> FindAsync(string number, DateTime sentAtUtc,
    CancellationToken ct)
  {
    // The clocks may differ a little.
    var from = Uri.EscapeDataString(Format(sentAtUtc.AddMinutes(-5)));
    var to = Uri.EscapeDataString(Format(sentAtUtc.AddDays(1)));
    var response = await AskAsync(HttpMethod.Get, "/api/v1.0/documents/search?direction=Sent"
      + $"&submissionDateFrom={from}&submissionDateTo={to}&internalID={Uri.EscapeDataString(number)}", null, ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);

    // Without this check, an unexpected answer would read as "it never arrived".
    if (!response.Value.IsSuccess || !Has(response.Value.Json, "result", JsonValueKind.Array)) return NoAnswer();

    var document = Items(response.Value.Json, "result")
      .FirstOrDefault(d => string.Equals(Text(d, "internalId"), number, StringComparison.OrdinalIgnoreCase));
    return Result.Success(Text(document, "uuid") is { Length: > 0 } uuid
      ? new ReceivedDocument(uuid, Text(document, "longId"))
      : null);
  }

  public async Task<Result<DocumentState>> GetStateAsync(string uuid, CancellationToken ct)
  {
    var response = await AskAsync(HttpMethod.Get, $"/api/v1.0/documents/{Uri.EscapeDataString(uuid)}/details", null, ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);
    if (!response.Value.IsSuccess) return NoAnswer();

    var document = response.Value.Json;
    var hasOpenCancellation = Text(document, "cancelRequestDate") is not null
      && Text(document, "declineCancelRequestDate") is null;
    ElectronicInvoiceStatus? status = Text(document, "status")?.ToLowerInvariant() switch
    {
      "submitted" => ElectronicInvoiceStatus.Submitted,
      "valid" => hasOpenCancellation ? ElectronicInvoiceStatus.CancellationRequested : ElectronicInvoiceStatus.Valid,
      "invalid" => ElectronicInvoiceStatus.Invalid,
      "rejected" => ElectronicInvoiceStatus.Rejected,
      "cancelled" => ElectronicInvoiceStatus.Cancelled,
      _ => null
    };
    if (status is null)
    {
      logger.LogError("The tax authority reported an unknown status for {Uuid}: {Status}", uuid, Text(document, "status"));
      return NoAnswer();
    }

    return new DocumentState(status, status == ElectronicInvoiceStatus.Invalid ? ValidationErrorsOf(document) : null);
  }

  public async Task<Result> CancelAsync(string uuid, string reason, CancellationToken ct)
  {
    var response = await AskAsync(HttpMethod.Put, $"/api/v1.0/documents/state/{Uri.EscapeDataString(uuid)}/state",
      JsonSerializer.Serialize(new { status = "cancelled", reason }), ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);
    if (response.Value.IsSuccess) return Result.Success();
    if ((int)response.Value.Status >= 500) return NoAnswer();

    var error = ErrorOf(response.Value.Json);
    return response.Value.Body.Contains("OperationPeriodOver", StringComparison.OrdinalIgnoreCase)
      ? BusinessRule.Broken("einvoice.cancel_too_late", error)
      : BusinessRule.Broken("einvoice.cancel_refused", error);
  }

  /// <summary>For calls that can safely be repeated, so no answer is only a reason to try again later.</summary>
  private async Task<Result<EtaResponse>> AskAsync(HttpMethod method, string path, string? json, CancellationToken ct)
  {
    try
    {
      var content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json");
      return await client.SendAsync(method, path, content, ct);
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
      logger.LogError(ex, "A call to the tax authority failed: {Path}", path);
      return NoAnswer();
    }
  }

  // The resilience handler has its own timeout exception, which this project doesn't know.
  private static bool IsTimeout(Exception ex) => ex.GetType().Name is "TimeoutRejectedException" or "BrokenCircuitException";

  private static Result NoAnswer() =>
    BusinessRule.Broken("einvoice.unavailable", "The tax authority gave no usable answer. Try again later.");

  private static Result SigningFailed(string message) => BusinessRule.Broken("einvoice.signing_failed", message);

  private static string Format(DateTime utc) =>
    utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

  private static string ValidationErrorsOf(JsonElement document)
  {
    var results = Property(document, "validationResults");
    var errors = Items(results, "validationSteps")
      .Where(step => Has(step, "error", JsonValueKind.Object))
      .Select(step => $"{Text(step, "name")}: {ErrorOf(step)}")
      .ToList();
    return errors.Count > 0 ? string.Join("; ", errors) : "The tax authority gave no reason.";
  }

  /// <summary>The message, and those of its details, of an answer that is or has an "error".</summary>
  private static string ErrorOf(JsonElement element)
  {
    var error = Has(element, "error", JsonValueKind.Object) ? Property(element, "error") : element;
    var messages = new List<string>();
    Collect(error);
    return messages.Count > 0 ? string.Join("; ", messages.Distinct()) : "The tax authority gave no reason.";

    void Collect(JsonElement e)
    {
      var message = Text(e, "message") ?? Text(e, "error") ?? Text(e, "code");
      if (!string.IsNullOrWhiteSpace(message))
      {
        messages.Add(Text(e, "target") is { Length: > 0 } target ? $"{message} ({target})" : message);
      }

      foreach (var name in new[] { "details", "innerError" })
        foreach (var detail in Items(e, name)) Collect(detail);
    }
  }

  private static bool Has(JsonElement element, string name, JsonValueKind kind) =>
    Property(element, name).ValueKind == kind;

  // The published pages and the real answers don't always agree on capitals, as in internalId and internalID.
  private static JsonElement Property(JsonElement element, string name) =>
    element.ValueKind == JsonValueKind.Object
      ? element.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value
      : default;

  private static string? Text(JsonElement element, string name) =>
    Property(element, name) is { ValueKind: JsonValueKind.String or JsonValueKind.Number } value
      ? value.ToString()
      : null;

  private static IEnumerable<JsonElement> Items(JsonElement element, string name) =>
    Property(element, name) is { ValueKind: JsonValueKind.Array } items ? items.EnumerateArray() : [];
}
