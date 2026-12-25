using System.Security.Cryptography.X509Certificates;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// The "ElectronicInvoicing" settings. The secret and the certificate password belong in user secrets or
/// environment variables, never in appsettings.json.
/// </summary>
public class EtaOptions
{
  public const string SectionName = "ElectronicInvoicing";

  /// <summary>False uses the tax authority's test system.</summary>
  public bool IsProduction { get; set; }

  /// <summary>The credentials that the tax authority's portal gives for the company's ERP system.</summary>
  public string? ClientId { get; set; }
  public string? ClientSecret { get; set; }

  /// <summary>The company's e-seal in the certificate store, where the driver of a USB token also shows it.</summary>
  public string? CertificateThumbprint { get; set; }
  public StoreLocation CertificateStore { get; set; } = StoreLocation.CurrentUser;

  /// <summary>Or a .pfx file with the e-seal.</summary>
  public string? CertificateFile { get; set; }
  public string? CertificatePassword { get; set; }

  /// <summary>How often to ask what became of the invoices that were sent.</summary>
  public TimeSpan StatusCheckInterval { get; set; } = TimeSpan.FromMinutes(1);

  public bool HasCertificate =>
    !string.IsNullOrWhiteSpace(CertificateThumbprint) || !string.IsNullOrWhiteSpace(CertificateFile);

  // The test system takes unsigned documents, so the connection can be tried before the e-seal arrives.
  public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
    && (HasCertificate || !IsProduction);

  public Uri IdentityUrl => new(IsProduction ? "https://id.eta.gov.eg" : "https://id.preprod.eta.gov.eg");

  public Uri ApiUrl => new(IsProduction
    ? "https://api.invoicing.eta.gov.eg"
    : "https://api.preprod.invoicing.eta.gov.eg");
}
