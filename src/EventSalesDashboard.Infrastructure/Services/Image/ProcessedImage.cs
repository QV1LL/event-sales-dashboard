using EventSalesDashboard.Core.Enums;

namespace EventSalesDashboard.Infrastructure.Services.Image;

public record ProcessedImage(
    int Width,
    int Height,
    IReadOnlyDictionary<ImageVariant, byte[]> Variants);
