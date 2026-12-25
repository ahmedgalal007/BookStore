using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace BookStore.Infrastructure.Eta;

/// <summary>
/// Signs with the company's e-seal, in the CAdES-BES format of the Egyptian signature authority (ITIDA).
/// https://www.eta.gov.eg/sites/default/files/2021-09/Digital%20Signature%20Format%20V1.1_final_0.pdf
/// </summary>
internal static class EtaSigner
{
  private const string DigestedData = "1.2.840.113549.1.7.5";
  private const string Sha256 = "2.16.840.1.101.3.4.2.1";
  private const string SigningCertificateV2 = "1.2.840.113549.1.9.16.2.47";

  public static string Sign(string canonicalText, X509Certificate2 certificate, DateTimeOffset now)
  {
    var content = new ContentInfo(new Oid(DigestedData), Encoding.UTF8.GetBytes(canonicalText));
    var message = new SignedCms(content, detached: true);
    var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, certificate)
    {
      DigestAlgorithm = new Oid(Sha256),
      IncludeOption = X509IncludeOption.EndCertOnly
    };
    signer.SignedAttributes.Add(new Pkcs9SigningTime(now.UtcDateTime));
    signer.SignedAttributes.Add(new AsnEncodedData(new Oid(SigningCertificateV2), IdentifyCertificate(certificate)));

    // Not silent: the driver of a USB token may have to ask for its PIN.
    message.ComputeSignature(signer, silent: false);
    return Convert.ToBase64String(message.Encode());
  }

  /// <summary>SigningCertificateV2 of RFC 5035. SHA-256 is its default algorithm, so it is left out.</summary>
  private static byte[] IdentifyCertificate(X509Certificate2 certificate)
  {
    var writer = new AsnWriter(AsnEncodingRules.DER);
    using (writer.PushSequence())
    using (writer.PushSequence())
    using (writer.PushSequence())
    {
      writer.WriteOctetString(SHA256.HashData(certificate.RawData));
    }

    return writer.Encode();
  }

  /// <returns>Null when the certificate or its private key isn't there.</returns>
  public static X509Certificate2? FindCertificate(EtaOptions options)
  {
    if (!string.IsNullOrWhiteSpace(options.CertificateFile))
    {
      return File.Exists(options.CertificateFile)
        ? X509CertificateLoader.LoadPkcs12FromFile(options.CertificateFile, options.CertificatePassword)
        : null;
    }

    using var store = new X509Store(StoreName.My, options.CertificateStore);
    store.Open(OpenFlags.ReadOnly);
    return store.Certificates
      .Find(X509FindType.FindByThumbprint, options.CertificateThumbprint!.Replace(" ", ""), validOnly: false)
      .FirstOrDefault(certificate => certificate.HasPrivateKey);
  }
}
