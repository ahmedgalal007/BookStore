using System.Text.Json;
using Ardalis.Result;
using BookStore.Core.ElectronicInvoiceAggregate;
using BookStore.UseCases.ElectronicInvoices;
using static BookStore.Infrastructure.Eta.EtaJson;

namespace BookStore.Infrastructure.Eta;

/// <summary>https://sdk.invoicing.eta.gov.eg/ereceiptapi/</summary>
internal class EtaReceiptAuthority(EtaPointOfSaleClient client, IOptions<EtaOptions> options,
  ILogger<EtaReceiptAuthority> logger) : IReceiptAuthority
{
  private readonly EtaOptions _options = options.Value;

  public TaxAuthorityConnection Connection =>
    !_options.PointOfSale.IsConfigured ? TaxAuthorityConnection.NotConfigured
      : _options.IsProduction ? TaxAuthorityConnection.Production
      : TaxAuthorityConnection.Test;

  public string DeviceSerialNumber => _options.PointOfSale.SerialNumber!;

  public PreparedReceipt Prepare(SaleReceiptData data, ReceiptHeader header) =>
    ToPrepared(EtaReceiptBuilder.Build(data, header));

  public PreparedReceipt PrepareReturn(ReturnReceiptData data, ReceiptHeader header) =>
    ToPrepared(EtaReceiptBuilder.BuildReturn(data, header));

  private PreparedReceipt ToPrepared(EtaReceipt receipt) =>
    new(EtaSerializer.ToJson(receipt), receipt.Header.Uuid, EtaReceiptBuilder.PublicUrl(receipt, _options.PortalUrl));

  public Task<Result> SignInAsync(CancellationToken ct) => client.SignInAsync(ct);

  // The tax authority says that it doesn't check signatures on receipts yet, and its own sample has none.
  public Task<SendOutcome> SendAsync(string content, CancellationToken ct) =>
    client.SubmitAsync("/api/v1/receiptsubmissions", $$"""{"receipts":[{{content}}],"signatures":[]}""", ct);

  public async Task<Result<ReceivedDocument?>> FindAsync(string uuid, CancellationToken ct)
  {
    var receipt = await FindAsync($"/api/v1/receipts/recent?Uuid={Uri.EscapeDataString(uuid)}&PageNo=1&PageSize=10",
      uuid, ct);
    if (!receipt.IsSuccess) return Result.Invalid(receipt.ValidationErrors);
    if (receipt.Value.ValueKind == JsonValueKind.Undefined) return Result.Success<ReceivedDocument?>(null);

    // Its status can only be asked for by the number of the submission.
    return Text(receipt.Value, "submissionUuid") is { Length: > 0 } submission
      ? new ReceivedDocument(uuid, Text(receipt.Value, "longId"), submission)
      : EtaClient.NoAnswer();
  }

  public async Task<Result<DocumentState>> GetStateAsync(string submissionId, string uuid, CancellationToken ct)
  {
    // The details of a single receipt are only given out while it is valid, so this asks about its submission.
    var receipt = await FindAsync($"/api/v1/receiptsubmissions/{Uri.EscapeDataString(submissionId)}/details"
      + "?PageNo=1&PageSize=10", uuid, ct);
    if (!receipt.IsSuccess) return Result.Invalid(receipt.ValidationErrors);

    ElectronicInvoiceStatus? status = Text(receipt.Value, "status")?.ToLowerInvariant() switch
    {
      null or "inprogress" or "submitted" => ElectronicInvoiceStatus.Submitted,
      "valid" => ElectronicInvoiceStatus.Valid,
      "invalid" => ElectronicInvoiceStatus.Invalid,
      "cancelled" => ElectronicInvoiceStatus.Cancelled,
      _ => null
    };
    if (status is null)
    {
      logger.LogError("The tax authority reported an unknown status for receipt {Uuid}: {Status}", uuid,
        Text(receipt.Value, "status"));
      return EtaClient.NoAnswer();
    }

    var errors = Items(receipt.Value, "errors").Select(ErrorOf).Distinct().ToList();
    return new DocumentState(status, status != ElectronicInvoiceStatus.Invalid ? null
      : errors.Count > 0 ? string.Join("; ", errors)
      : "The tax authority gave no reason.");
  }

  /// <summary>Finds a receipt in a list of them. It is undefined when the list doesn't have it.</summary>
  private async Task<Result<JsonElement>> FindAsync(string path, string uuid, CancellationToken ct)
  {
    var response = await client.AskAsync(HttpMethod.Get, path, null, ct);
    if (!response.IsSuccess) return Result.Invalid(response.ValidationErrors);

    // Without this check, an unexpected answer would read as "it isn't there".
    if (!response.Value.IsSuccess || !Has(response.Value.Json, "receipts", JsonValueKind.Array))
      return EtaClient.NoAnswer();

    return Items(response.Value.Json, "receipts")
      .FirstOrDefault(r => string.Equals(Text(r, "uuid"), uuid, StringComparison.OrdinalIgnoreCase));
  }
}
