using System.Security.Cryptography;
using System.Text.Json;
using Ardalis.Result;
using BookStore.Core;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using static BookStore.Infrastructure.Eta.EtaJson;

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

  public Task<SendOutcome> SendAsync(string content, CancellationToken ct) =>
    client.SubmitAsync("/api/v1.0/documentsubmissions/", $$"""{"documents":[{{content}}]}""", ct);

  public async Task<Result<ReceivedDocument?>> FindAsync(string number, DateTime sentAtUtc,
    CancellationToken ct)
  {
    // The clocks may differ a little.
    var from = Uri.EscapeDataString(EtaDocumentBuilder.Format(sentAtUtc.AddMinutes(-5)));
    var to = Uri.EscapeDataString(EtaDocumentBuilder.Format(sentAtUtc.AddDays(1)));
    var response = await client.AskAsync(HttpMethod.Get, "/api/v1.0/documents/search?direction=Sent"
      + $"&submissionDateFrom={from}&submissionDateTo={to}&internalID={Uri.EscapeDataString(number)}", null, ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);

    // Without this check, an unexpected answer would read as "it never arrived".
    if (!response.Value.IsSuccess || !Has(response.Value.Json, "result", JsonValueKind.Array)) return EtaClient.NoAnswer();

    var document = Items(response.Value.Json, "result")
      .FirstOrDefault(d => string.Equals(Text(d, "internalId"), number, StringComparison.OrdinalIgnoreCase));
    return Result.Success(Text(document, "uuid") is { Length: > 0 } uuid
      ? new ReceivedDocument(uuid, Text(document, "longId"), Text(document, "submissionUUID"))
      : null);
  }

  public async Task<Result<DocumentState>> GetStateAsync(string uuid, CancellationToken ct)
  {
    var response = await client.AskAsync(HttpMethod.Get, $"/api/v1.0/documents/{Uri.EscapeDataString(uuid)}/details", null, ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);
    if (!response.Value.IsSuccess) return EtaClient.NoAnswer();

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
      return EtaClient.NoAnswer();
    }

    return new DocumentState(status, status == ElectronicInvoiceStatus.Invalid ? ValidationErrorsOf(document) : null);
  }

  public async Task<Result> CancelAsync(string uuid, string reason, CancellationToken ct)
  {
    var response = await client.AskAsync(HttpMethod.Put, $"/api/v1.0/documents/state/{Uri.EscapeDataString(uuid)}/state",
      JsonSerializer.Serialize(new { status = "cancelled", reason }), ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);
    if (response.Value.IsSuccess) return Result.Success();
    if ((int)response.Value.Status >= 500) return EtaClient.NoAnswer();

    var error = ErrorOf(response.Value.Json);
    return response.Value.Body.Contains("OperationPeriodOver", StringComparison.OrdinalIgnoreCase)
      ? BusinessRule.Broken("einvoice.cancel_too_late", error)
      : BusinessRule.Broken("einvoice.cancel_refused", error);
  }

  private static Result SigningFailed(string message) => BusinessRule.Broken("einvoice.signing_failed", message);

  private static string ValidationErrorsOf(JsonElement document)
  {
    var results = Property(document, "validationResults");
    var errors = Items(results, "validationSteps")
      .Where(step => Has(step, "error", JsonValueKind.Object))
      .Select(step => $"{Text(step, "name")}: {ErrorOf(step)}")
      .ToList();
    return errors.Count > 0 ? string.Join("; ", errors) : "The tax authority gave no reason.";
  }
}
