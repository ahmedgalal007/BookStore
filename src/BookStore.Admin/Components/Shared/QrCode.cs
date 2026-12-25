using QRCoder;

namespace BookStore.Admin.Components.Shared;

public static class QrCode
{
  /// <summary>An image for the src of an img element.</summary>
  public static string ToDataUri(string text)
  {
    using var data = QRCodeGenerator.GenerateQrCode(text, QRCodeGenerator.ECCLevel.M);
    using var image = new PngByteQRCode(data);
    return $"data:image/png;base64,{Convert.ToBase64String(image.GetGraphic(pixelsPerModule: 6))}";
  }
}
