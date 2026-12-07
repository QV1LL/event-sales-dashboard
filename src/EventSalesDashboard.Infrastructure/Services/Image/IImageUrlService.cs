using EventSalesDashboard.Core.Enums;
using ImageEntity = EventSalesDashboard.Core.Entities.Image;

namespace EventSalesDashboard.Infrastructure.Services.Image;

public interface IImageUrlService
{
  string GetUrl(ImageEntity image, ImageVariant variant);
}
