using BookStore.Infrastructure.Catalog;
using SkiaSharp;

namespace BookStore.IntegrationTests.Catalog;

public class CoverPictureMakerTests
{
  private readonly CoverPictureMaker _maker = new();

  [Theory]
  [InlineData(SKEncodedImageFormat.Jpeg)]
  [InlineData(SKEncodedImageFormat.Png)]
  [InlineData(SKEncodedImageFormat.Webp)]
  public void MakesBothSizesAsWebp(SKEncodedImageFormat format)
  {
    var cover = _maker.Make(Draw(1600, 2000, format)).ShouldNotBeNull();

    ReadInfo(cover.Large).ShouldBe((SKEncodedImageFormat.Webp, 800, 1000));
    ReadInfo(cover.Small).ShouldBe((SKEncodedImageFormat.Webp, 400, 500));
  }

  [Fact]
  public void ShrinksLargePhotosAndKeepsSmallPictures()
  {
    var photo = _maker.Make(Draw(6000, 8000, SKEncodedImageFormat.Jpeg)).ShouldNotBeNull();
    ReadInfo(photo.Large).ShouldBe((SKEncodedImageFormat.Webp, 800, 1067));

    var small = _maker.Make(Draw(100, 150, SKEncodedImageFormat.Png)).ShouldNotBeNull();
    ReadInfo(small.Large).ShouldBe((SKEncodedImageFormat.Webp, 100, 150));
  }

  // The stored picture is 300 x 200 with one red corner. The EXIF note says how to turn it.
  [Theory]
  [InlineData(1, 300, 200, 10, 10)]
  [InlineData(2, 300, 200, 290, 10)]
  [InlineData(3, 300, 200, 290, 190)]
  [InlineData(4, 300, 200, 10, 190)]
  [InlineData(5, 200, 300, 10, 10)]
  [InlineData(6, 200, 300, 190, 10)]
  [InlineData(7, 200, 300, 190, 290)]
  [InlineData(8, 200, 300, 10, 290)]
  public void TurnsPhotosUpright(byte orientation, int width, int height, int redX, int redY)
  {
    var cover = _maker.Make(AddOrientation(Draw(300, 200, SKEncodedImageFormat.Jpeg), orientation)).ShouldNotBeNull();

    using var picture = SKBitmap.Decode(cover.Large);
    (picture.Width, picture.Height).ShouldBe((width, height));
    var corner = picture.GetPixel(redX, redY);
    corner.Red.ShouldBeGreaterThan((byte)200);
    corner.Blue.ShouldBeLessThan((byte)80);
    picture.GetPixel(width - 1 - redX, height - 1 - redY).Blue.ShouldBeGreaterThan((byte)200);
  }

  [Fact]
  public void RefusesOtherFiles()
  {
    _maker.Make([]).ShouldBeNull();
    _maker.Make("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8.ToArray()).ShouldBeNull();
    _maker.Make(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")).ShouldBeNull();
    _maker.Make(Draw(300, 200, SKEncodedImageFormat.Jpeg)[..400]).ShouldBeNull();
  }

  private static byte[] Draw(int width, int height, SKEncodedImageFormat format)
  {
    using var bitmap = new SKBitmap(width, height);
    using (var canvas = new SKCanvas(bitmap))
    {
      canvas.Clear(SKColors.Blue);
      using var red = new SKPaint { Color = SKColors.Red };
      canvas.DrawRect(0, 0, width / 4f, height / 4f, red);
    }

    using var data = bitmap.Encode(format, 90);
    return data.ToArray();
  }

  /// <summary>Puts an EXIF block with only the orientation after the first two bytes of a JPEG.</summary>
  private static byte[] AddOrientation(byte[] jpeg, byte orientation) =>
  [
    .. jpeg[..2],
    0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM\0*"u8, 0, 0, 0, 8,
    0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, orientation, 0, 0, 0, 0, 0, 0,
    .. jpeg[2..]
  ];

  private static (SKEncodedImageFormat, int, int) ReadInfo(byte[] file)
  {
    using var codec = SKCodec.Create(new MemoryStream(file));
    return (codec.EncodedFormat, codec.Info.Width, codec.Info.Height);
  }
}
