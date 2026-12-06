using Amazon.S3;
using Amazon.S3.Model;
using EventSalesDashboard.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Infrastructure.Services.Storage;

public class S3BlobStorage(IAmazonS3 s3, IOptions<S3Options> options) : IBlobStorage
{
  private readonly string _bucket = options.Value.Bucket;

  public async Task UploadAsync(string key, byte[] data, string contentType, string? cacheControl, CancellationToken ct)
  {
    using var stream = new MemoryStream(data, writable: false);
    var request = new PutObjectRequest
    {
      BucketName = _bucket,
      Key = key,
      InputStream = stream,
      ContentType = contentType
    };
    if (cacheControl is not null) request.Headers.CacheControl = cacheControl;

    await s3.PutObjectAsync(request, ct);
  }

  public Task DeleteAsync(IEnumerable<string> keys, CancellationToken ct) =>
      s3.DeleteObjectsAsync(new DeleteObjectsRequest
      {
        BucketName = _bucket,
        Objects = keys.Select(k => new KeyVersion { Key = k }).ToList()
      }, ct);
}
