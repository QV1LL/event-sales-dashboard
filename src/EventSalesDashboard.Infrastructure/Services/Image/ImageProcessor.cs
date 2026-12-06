using EventSalesDashboard.Core.Enums;
using FluentResults;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using Img = SixLabors.ImageSharp.Image;

namespace EventSalesDashboard.Infrastructure.Services.Image;

public sealed class ImageProcessor : IImageProcessor
{
  private const long MaxPixels = 40_000_000;
  private static readonly SemaphoreSlim Gate = new(Environment.ProcessorCount);
  private static readonly WebpEncoder Encoder = new() { Quality = 80 };

  public async Task<Result<ProcessedImage>> ProcessAsync(Stream input, CancellationToken ct)
  {
    if (!await Gate.WaitAsync(TimeSpan.FromSeconds(10), ct))
      return Result.Fail("Server is busy, try again later");

    try
    {
      var info = await Img.IdentifyAsync(input, ct);

      if ((long)info.Width * info.Height > MaxPixels)
        return Result.Fail("Image is too large");

      input.Position = 0;
      using var image = await Img.LoadAsync(input, ct);
      image.Mutate(x => x.AutoOrient());
      image.Metadata.ExifProfile = null;

      var variants = new Dictionary<ImageVariant, byte[]>();

      foreach (var variant in Enum.GetValues<ImageVariant>())
        variants[variant] = await EncodeAsync(image, (int)variant, ct);

      return Result.Ok(new ProcessedImage(image.Width, image.Height, variants));
    }
    catch (ImageFormatException)
    {
      return Result.Fail("Unsupported or corrupted image");
    }
    finally
    {
      Gate.Release();
    }
  }

  private static async Task<byte[]> EncodeAsync(Img image, int size, CancellationToken ct)
  {
    using var ms = new MemoryStream();

    if (image.Width <= size && image.Height <= size)
    {
      await image.SaveAsWebpAsync(ms, Encoder, ct);
    }
    else
    {
      using var copy = image.Clone(x => x.Resize(new ResizeOptions
      {
        Size = new Size(size, size),
        Mode = ResizeMode.Max
      }));
      await copy.SaveAsWebpAsync(ms, Encoder, ct);
    }

    return ms.ToArray();
  }
}
