namespace EventSalesDashboard.Infrastructure.Services.Storage;

public interface IBlobStorage
{
  Task UploadAsync(string key, byte[] data, string contentType, string? cacheControl, CancellationToken ct);
  Task DeleteAsync(IEnumerable<string> keys, CancellationToken ct);
}
