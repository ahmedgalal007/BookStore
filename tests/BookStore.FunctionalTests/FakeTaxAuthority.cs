using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using BookStore.Infrastructure.Eta;

namespace BookStore.FunctionalTests;

/// <summary>Behaves like the tax authority's test system, as its public documentation describes it.</summary>
public class FakeTaxAuthority : HttpMessageHandler
{
  public const string ClientId = "test-client";
  public const string ClientSecret = "test-secret";
  public const string PointOfSaleClientId = "test-pos-client";
  public const string PointOfSale = "POS-1";
  public const string PreSharedKey = "test-key";
  public const string CertificatePassword = "test-certificate";

  private readonly ConcurrentDictionary<string, Document> _documents = new();
  private readonly ConcurrentQueue<Document> _receipts = new();
  private readonly string _folder = Directory.CreateTempSubdirectory("bookstore-eta-").FullName;

  public string CertificateFile => Path.Combine(_folder, "e-seal.pfx");

  /// <summary>False when the point of sale can't sign in.</summary>
  public bool TakesReceipts { get; set; } = true;

  /// <summary>What to do with the next documents of an invoice, by its number. Valid when it isn't here.</summary>
  public ConcurrentDictionary<string, Behaviour> Behaviours { get; } = new();

  public FakeTaxAuthority()
  {
    using var key = RSA.Create(2048);
    var request = new CertificateRequest("CN=Test e-seal", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    File.WriteAllBytes(CertificateFile, certificate.Export(X509ContentType.Pfx, CertificatePassword));
  }

  public enum Behaviour
  {
    Refuse,
    FindMistakes,

    /// <summary>Takes the document in, but the answer gets lost.</summary>
    LoseAnswer,

    /// <summary>Too many days have passed.</summary>
    RefuseCancellation
  }

  public JsonElement DocumentOf(string invoiceNumber) =>
    _documents.Values.Single(d => d.Number == invoiceNumber).Content;

  public int CountOf(string invoiceNumber) => _documents.Values.Count(d => d.Number == invoiceNumber);

  /// <summary>Every receipt that arrived, also those with mistakes, oldest first.</summary>
  public IReadOnlyList<JsonElement> Receipts => _receipts.Select(r => r.Content).ToList();

  public IReadOnlyList<JsonElement> ReceiptsOf(string number) =>
    _receipts.Where(r => r.Number == number).Select(r => r.Content).ToList();

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
  {
    var uri = request.RequestUri!;
    if (uri.ToString() == "https://id.preprod.eta.gov.eg/connect/token") return await SignInAsync(request, ct);

    uri.Host.ShouldBe("api.preprod.invoicing.eta.gov.eg");

    var path = uri.AbsolutePath;
    if (path.StartsWith("/api/v1/receipt")) return await AnswerPointOfSaleAsync(request, path, ct);
    if (request.Headers.Authorization?.ToString() != "Bearer test-token") return new(HttpStatusCode.Unauthorized);

    if (path == "/api/v1.0/documentsubmissions/")
      return Submit(await request.Content!.ReadFromJsonAsync<JsonElement>(ct));
    if (path == "/api/v1.0/documents/search")
      return Search(Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query)["internalID"].ToString());

    var uuid = path.Split('/')[^2];
    if (path.EndsWith("/details")) return Details(_documents[uuid]);
    if (path.EndsWith("/state") && request.Method == HttpMethod.Put) return Cancel(_documents[uuid]);
    return new(HttpStatusCode.NotFound);
  }

  private async Task<HttpResponseMessage> AnswerPointOfSaleAsync(HttpRequestMessage request, string path,
    CancellationToken ct)
  {
    if (request.Headers.Authorization?.ToString() != "Bearer pos-token") return new(HttpStatusCode.Unauthorized);

    if (path == "/api/v1/receiptsubmissions")
      return SubmitReceipt(await request.Content!.ReadFromJsonAsync<JsonElement>(ct));
    if (path == "/api/v1/receipts/recent")
    {
      var uuid = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(request.RequestUri!.Query)["Uuid"].ToString();
      return Json(HttpStatusCode.OK, new
      {
        receipts = _receipts.Where(r => r.Uuid == uuid).Select(r => new { uuid, submissionUuid = $"S-{uuid}", status = "valid" })
      });
    }

    var receipt = _receipts.Single(r => path == $"/api/v1/receiptsubmissions/S-{r.Uuid}/details");
    var hasMistakes = Behaviours.TryGetValue(receipt.Number, out var behaviour) && behaviour == Behaviour.FindMistakes;
    return Json(HttpStatusCode.OK, new
    {
      submissionUuid = $"S-{receipt.Uuid}",
      receipts = new[]
      {
        new
        {
          uuid = receipt.Uuid,
          status = hasMistakes ? "Invalid" : "Valid",
          errors = hasMistakes ? new[] { new { error = new { errorCode = "CV307", error = "Unknown item code" } } } : []
        }
      }
    });
  }

  private HttpResponseMessage SubmitReceipt(JsonElement body)
  {
    var content = body.GetProperty("receipts").EnumerateArray().Single();
    var header = content.GetProperty("header");
    var uuid = header.GetProperty("uuid").GetString()!;
    var number = header.GetProperty("receiptNumber").GetString()!;

    // The number of a receipt is the hash of everything else on it.
    var text = EtaSerializer.ToCanonicalText(content.GetRawText().Replace($"\"uuid\":\"{uuid}\"", "\"uuid\":\"\""));
    uuid.ShouldBe(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
    _receipts.ShouldNotContain(r => r.Uuid == uuid);

    var behaviour = Behaviours.TryGetValue(number, out var chosen) ? chosen : (Behaviour?)null;
    if (behaviour == Behaviour.Refuse)
    {
      return Json(HttpStatusCode.Accepted, new
      {
        submissionUUID = (string?)null,
        acceptedDocuments = Array.Empty<object>(),
        rejectedDocuments = new[]
        {
          new { receiptNumber = number, uuid, error = new { message = "Issuance date is out of range", target = uuid } }
        }
      });
    }

    _receipts.Enqueue(new Document(uuid, number, content));
    if (behaviour == Behaviour.LoseAnswer) throw new HttpRequestException("The connection was lost.");

    return Json(HttpStatusCode.Accepted, new
    {
      submissionUUID = $"S-{uuid}",
      acceptedDocuments = new[] { new { uuid, longId = "L1", receiptNumber = number } },
      rejectedDocuments = Array.Empty<object>()
    });
  }

  private async Task<HttpResponseMessage> SignInAsync(HttpRequestMessage request, CancellationToken ct)
  {
    if (request.Headers.TryGetValues("posserial", out var serial))
    {
      var form = await request.Content!.ReadAsStringAsync(ct);
      var isKnown = serial.Single() == PointOfSale && request.Headers.GetValues("presharedkey").Single() == PreSharedKey
        && request.Headers.Contains("pososversion") && request.Headers.Contains("posmodelframework")
        && form == $"grant_type=client_credentials&client_id={PointOfSaleClientId}&client_secret={ClientSecret}";

      // It ends at once, so that every test sees whether the sign-in works now.
      return isKnown && TakesReceipts
        ? Json(HttpStatusCode.OK, new { access_token = "pos-token", token_type = "Bearer", expires_in = 60 })
        : Json(HttpStatusCode.BadRequest, new { error = "invalid_posserial" });
    }

    var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}"));
    return request.Headers.Authorization?.ToString() == $"Basic {credentials}"
      ? Json(HttpStatusCode.OK, new { access_token = "test-token", token_type = "Bearer", expires_in = 3600 })
      : Json(HttpStatusCode.BadRequest, new { error = "invalid_client" });
  }

  private HttpResponseMessage Submit(JsonElement body)
  {
    var content = body.GetProperty("documents").EnumerateArray().Single();
    CheckSignature(content);

    var number = content.GetProperty("internalID").GetString()!;
    var behaviour = Behaviours.TryGetValue(number, out var chosen) ? chosen : (Behaviour?)null;
    if (behaviour == Behaviour.Refuse)
    {
      return Json(HttpStatusCode.Accepted, new
      {
        submissionId = (string?)null,
        acceptedDocuments = Array.Empty<object>(),
        rejectedDocuments = new[]
        {
          new { internalId = number, error = new { code = "Error", message = "Validation Error", target = number,
            details = new[] { new { code = "4043", message = "Unknown item code", target = "itemCode" } } } }
        }
      });
    }

    var document = new Document(Guid.NewGuid().ToString("N")[..26], number, content);
    _documents[document.Uuid] = document;
    if (behaviour == Behaviour.LoseAnswer) throw new HttpRequestException("The connection was lost.");

    return Json(HttpStatusCode.Accepted, new
    {
      submissionId = "S1",
      acceptedDocuments = new[] { new { uuid = document.Uuid, longId = "L1", internalId = number } },
      rejectedDocuments = Array.Empty<object>()
    });
  }

  private HttpResponseMessage Search(string number) => Json(HttpStatusCode.OK, new
  {
    result = _documents.Values.Where(d => d.Number == number)
      .Select(d => new { uuid = d.Uuid, longId = "L1", internalId = d.Number }),
    metadata = new { continuationToken = "EndofResultSet" }
  });

  private HttpResponseMessage Details(Document document)
  {
    if (Behaviours.TryGetValue(document.Number, out var behaviour) && behaviour == Behaviour.FindMistakes)
    {
      return Json(HttpStatusCode.OK, new
      {
        status = "Invalid",
        validationResults = new
        {
          status = "Invalid",
          validationSteps = new object[]
          {
            new { name = "Structure", status = "Valid" },
            new { name = "Taxpayer", status = "Invalid", error = new { message = "The buyer isn't registered" } }
          }
        }
      });
    }

    return Json(HttpStatusCode.OK, new { status = document.IsCancelled ? "Cancelled" : "Valid" });
  }

  private HttpResponseMessage Cancel(Document document)
  {
    if (Behaviours.TryGetValue(document.Number, out var behaviour) && behaviour == Behaviour.RefuseCancellation)
    {
      return Json(HttpStatusCode.BadRequest, new { error = new { code = "OperationPeriodOver", message = "Too late" } });
    }

    document.IsCancelled = true;
    return Json(HttpStatusCode.OK, true);
  }

  private static void CheckSignature(JsonElement document)
  {
    var signature = document.GetProperty("signatures").EnumerateArray().Single();
    signature.GetProperty("signatureType").GetString().ShouldBe("I");

    var unsigned = document.EnumerateObject().Where(p => p.Name != "signatures")
      .Select(p => $"\"{p.Name}\":{p.Value.GetRawText()}");
    var text = EtaSerializer.ToCanonicalText($"{{{string.Join(",", unsigned)}}}");

    var message = new SignedCms(new ContentInfo(Encoding.UTF8.GetBytes(text)), detached: true);
    message.Decode(Convert.FromBase64String(signature.GetProperty("value").GetString()!));
    message.CheckSignature(verifySignatureOnly: true);
  }

  private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
    new(status) { Content = JsonContent.Create(body) };

  public void DeleteCertificate() => Directory.Delete(_folder, recursive: true);

  private record Document(string Uuid, string Number, JsonElement Content)
  {
    public bool IsCancelled { get; set; }
  }
}
