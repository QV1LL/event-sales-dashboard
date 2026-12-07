using Amazon.S3;
using Amazon.S3.Model;
using EventSalesDashboard.Core.Enums;
using EventSalesDashboard.Infrastructure.Options;
using ImageEntity = EventSalesDashboard.Core.Entities.Image;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Infrastructure.Services.Image;

public sealed class ImageUrlService(IAmazonS3 s3, IOptions<S3Options> options) : IImageUrlService
{
  public static readonly TimeSpan UrlLifetime = TimeSpan.FromDays(1);

  private readonly IAmazonS3 _s3 = s3;
  private readonly S3Options _options = options.Value;

  public string GetUrl(ImageEntity image, ImageVariant variant) =>
      _s3.GetPreSignedURL(new GetPreSignedUrlRequest
      {
        BucketName = _options.Bucket,
        Key = image.GetKey(variant),
        Verb = HttpVerb.GET,
        Expires = DateTime.UtcNow.Add(UrlLifetime)
      });
}
