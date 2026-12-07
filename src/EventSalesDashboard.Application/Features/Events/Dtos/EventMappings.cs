using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Core.Enums;
using EventSalesDashboard.Infrastructure.Services.Image;

namespace EventSalesDashboard.Application.Features.Events.Dtos;

public static class EventMappings
{
    public static EventResponse ToResponseDto(this Event e, IImageUrlService imageUrls) =>
        new(
            e.Id,
            e.Title,
            e.Description,
            e.Category,
            e.Location,
            e.BeginAt,
            e.EndAt,
            e.Organizers,
            e.Image.ToDto(imageUrls));

    public static PagedResponse<EventResponse> ToResponseDto(
        this PagedResponse<Event> page,
        IImageUrlService imageUrls) =>
        new(
            page.Items.Select(e => e.ToResponseDto(imageUrls)).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount,
            page.TotalPages);

    public static ImageDto? ToDto(this Image? image, IImageUrlService imageUrls) =>
        image is null
            ? null
            : new ImageDto(
                imageUrls.GetUrl(image, ImageVariant.Thumb),
                imageUrls.GetUrl(image, ImageVariant.Md),
                imageUrls.GetUrl(image, ImageVariant.Lg),
                image.Width,
                image.Height);
}
