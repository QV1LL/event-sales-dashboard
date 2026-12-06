using FluentResults;

namespace EventSalesDashboard.Infrastructure.Services.Image;

public interface IImageProcessor
{
  Task<Result<ProcessedImage>> ProcessAsync(Stream input, CancellationToken ct);
}
