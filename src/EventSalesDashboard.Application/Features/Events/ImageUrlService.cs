using Amazon.S3;
using Amazon.S3.Model;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Core.Enums;
using EventSalesDashboard.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Application.Features.Events;

public sealed class ImageUrlService
{
  public static readonly TimeSpan UrlLifetime = TimeSpan.FromDays(1);

  private readonly IAmazonS3 _s3;
  private readonly S3Options _options;

  public ImageUrlService(IAmazonS3 s3, IOptions<S3Options> options)
  {
    _s3 = s3;
    _options = options.Value;
  }

  public string GetUrl(Image image, ImageVariant variant) =>
      _s3.GetPreSignedURL(new GetPreSignedUrlRequest
      {
        BucketName = _options.Bucket,
        Key = image.GetKey(variant),
        Verb = HttpVerb.GET,
        Expires = DateTime.UtcNow.Add(UrlLifetime)
      });

  public ImageDto? ToDto(Image? image) =>
      image is null
          ? null
          : new ImageDto(
              GetUrl(image, ImageVariant.Thumb),
              GetUrl(image, ImageVariant.Md),
              GetUrl(image, ImageVariant.Lg),
              image.Width,
              image.Height);
}
