using EventSalesDashboard.Core.Enums;
using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Image : BaseEntity
{
  public const string ContentType = "image/webp";
  public const int MaxAltTextLength = 200;

  public string StorageId { get; private set; } = string.Empty;
  public int Width { get; private set; }
  public int Height { get; private set; }

  public Guid OwnerId { get; set; }
  public User Owner { get; set; }

  private Image() { }

  private Image(
      string storageId,
      int width,
      int height,
      User owner)
  {
    StorageId = storageId;
    Width = width;
    Height = height;
    Owner = owner;
    OwnerId = owner.Id;
  }

  public static Result<Image> Create(
      string storageId,
      int width,
      int height,
      User owner)
  {
    if (!Guid.TryParseExact(storageId, "N", out _))
      return Result.Fail("Storage id must be a valid GUID in 'N' format");

    if (width <= 0 || height <= 0)
      return Result.Fail("Image dimensions must be positive");

    return Result.Ok(new Image(storageId, width, height, owner));
  }

  public static string KeyFor(string storageId, ImageVariant variant) =>
      $"images/{storageId}/{variant.ToString().ToLowerInvariant()}.webp";

  public string GetKey(ImageVariant variant) => KeyFor(StorageId, variant);

  public string GetUrl(string cdnBase, ImageVariant variant) =>
      $"{cdnBase.TrimEnd('/')}/{GetKey(variant)}";
}
