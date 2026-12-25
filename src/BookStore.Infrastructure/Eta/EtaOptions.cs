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

  /// <summary>How often to send the receipts that are due, and to ask what became of everything that was sent.</summary>
  public TimeSpan StatusCheckInterval { get; set; } = TimeSpan.FromMinutes(1);

  /// <summary>For e-receipts. They need no e-seal.</summary>
  public EtaPointOfSaleOptions PointOfSale { get; set; } = new();

  public bool HasCertificate =>
    !string.IsNullOrWhiteSpace(CertificateThumbprint) || !string.IsNullOrWhiteSpace(CertificateFile);

  // The test system takes unsigned documents, so the connection can be tried before the e-seal arrives.
  public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
    && (HasCertificate || !IsProduction);

  public Uri IdentityUrl => new(IsProduction ? "https://id.eta.gov.eg" : "https://id.preprod.eta.gov.eg");

  public Uri ApiUrl => new(IsProduction
    ? "https://api.invoicing.eta.gov.eg"
    : "https://api.preprod.invoicing.eta.gov.eg");

  /// <summary>Where customers can look at their receipts.</summary>
  public Uri PortalUrl => new(IsProduction
    ? "https://invoicing.eta.gov.eg"
    : "https://preprod.invoicing.eta.gov.eg");
}

/// <summary>What the tax authority's portal knows about this system as a point of sale.</summary>
public class EtaPointOfSaleOptions
{
  public string? ClientId { get; set; }
  public string? ClientSecret { get; set; }
  public string? SerialNumber { get; set; }
  public string? PreSharedKey { get; set; }

  /// <summary>The operating system and model that were registered. These are the values of the published examples.</summary>
  public string OsVersion { get; set; } = "os";
  public string ModelFramework { get; set; } = "1";

  public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
    && !string.IsNullOrWhiteSpace(SerialNumber);
}
