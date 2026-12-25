using BookStore.Core.BookAggregate;
using BookStore.UseCases.Books;
using SkiaSharp;

namespace BookStore.Infrastructure.Catalog;

/// <summary>
/// Draws the uploaded picture again as WebP in the sizes that the storefront needs. Nothing else of the file is kept,
/// such as the place where a photo was taken.
/// </summary>
public class CoverPictureMaker : ICoverPictureMaker
{
  private const int Quality = 82;
  private static readonly SKSizeI _large = new(800, 1200);
  private static readonly SKSizeI _small = new(400, 600);

  // A small file can hold a picture that needs gigabytes of memory.
  private const long MaxPixels = 50_000_000;

  public BookCover? Make(byte[] file)
  {
    using var data = SKData.CreateCopy(file);
    using var codec = SKCodec.Create(data);
    if (codec?.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
    {
      return null;
    }

    using var picture = Read(codec);
    if (picture is null) return null;

    return new BookCover(Encode(picture, _large), Encode(picture, _small));
  }

  private static SKBitmap? Read(SKCodec codec)
  {
    // JPEG and WebP can be read at a smaller size, which saves memory. Twice the needed size keeps it sharp.
    var full = codec.Info.Size;
    var scale = 2f * _large.Height / Math.Min(full.Width, full.Height);
    var size = scale < 1 ? codec.GetScaledDimensions(scale) : full;
    if ((long)size.Width * size.Height > MaxPixels) return null;

    var info = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul,
      SKColorSpace.CreateSrgb());
    using var stored = new SKBitmap(info);
    if (codec.GetPixels(info, stored.GetPixels()) != SKCodecResult.Success) return null;

    return TurnUpright(stored, codec.EncodedOrigin);
  }

  /// <summary>Phones store photos sideways, with a note about which side is up.</summary>
  private static SKBitmap TurnUpright(SKBitmap stored, SKEncodedOrigin origin)
  {
    float w = stored.Width, h = stored.Height;
    var matrix = origin switch
    {
      SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
      SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
      SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
      SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
      SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
      SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
      SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
      _ => SKMatrix.Identity
    };
    var isSideways = origin >= SKEncodedOrigin.LeftTop;

    var upright = new SKBitmap(stored.Info.WithSize(
      isSideways ? stored.Height : stored.Width, isSideways ? stored.Width : stored.Height));
    using var canvas = new SKCanvas(upright);
    canvas.Clear(SKColors.Transparent);
    canvas.SetMatrix(matrix);
    canvas.DrawBitmap(stored, 0, 0, SKSamplingOptions.Default);
    return upright;
  }

  /// <summary>Fits the picture into the size. It never makes it larger.</summary>
  private static byte[] Encode(SKBitmap picture, SKSizeI size)
  {
    var scale = Math.Min(1f, Math.Min((float)size.Width / picture.Width, (float)size.Height / picture.Height));
    var info = picture.Info.WithSize(
      Math.Max(1, (int)MathF.Round(picture.Width * scale)), Math.Max(1, (int)MathF.Round(picture.Height * scale)));
    using var resized = picture.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
      ?? throw new InvalidOperationException("The cover could not be resized.");
    using var encoded = resized.Encode(SKEncodedImageFormat.Webp, Quality)
      ?? throw new InvalidOperationException("The cover could not be saved as WebP.");
    return encoded.ToArray();
  }
}
