using Ardalis.Result;
using BookStore.Core;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Calls the tax authority's API as a point of sale, which has credentials of its own.
/// https://sdk.invoicing.eta.gov.eg/ereceiptapi/01-authenticate-pos/
/// </summary>
internal class EtaPointOfSaleClient(IHttpClientFactory httpClients, IOptions<EtaOptions> options, TimeProvider clock,
  ILogger<EtaClient> logger) : EtaClient(httpClients, options, clock, logger)
{
  public async Task<Result> SignInAsync(CancellationToken ct)
  {
    try
    {
      await GetTokenAsync(ct);
      return Result.Success();
    }
    catch (EtaSignInException ex)
    {
      Logger.LogError(ex, "Signing in to the tax authority as a point of sale failed");
      return BusinessRule.Broken("receipt.sign_in_failed", ex.Message);
    }
  }

  protected override void AddCredentials(HttpRequestMessage request)
  {
    var pointOfSale = Options.PointOfSale;
    request.Headers.Add("posserial", pointOfSale.SerialNumber);
    request.Headers.Add("pososversion", pointOfSale.OsVersion);
    request.Headers.Add("posmodelframework", pointOfSale.ModelFramework);
    request.Headers.Add("presharedkey", pointOfSale.PreSharedKey ?? "");
    request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
    {
      ["grant_type"] = "client_credentials",
      ["client_id"] = pointOfSale.ClientId!,
      ["client_secret"] = pointOfSale.ClientSecret!
    });
  }
}
