using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Core.Entities;

namespace EventSalesDashboard.Application.Features.Events.Dtos;

public sealed record ImageDto(
    string Thumb,
    string Md,
    string Lg,
    int Width,
    int Height);

public sealed record EventResponse(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string Location,
    DateTimeOffset BeginAt,
    DateTimeOffset? EndAt,
    List<string> Organizers,
    ImageDto? Image);

public static class EventMappings
{
    public static EventResponse ToResponseDto(this Event e, ImageUrlService imageUrls) =>
        new(
            e.Id,
            e.Title,
            e.Description,
            e.Category,
            e.Location,
            e.BeginAt,
            e.EndAt,
            e.Organizers,
            imageUrls.ToDto(e.Image));

    public static PagedResponse<EventResponse> ToResponseDto(
        this PagedResponse<Event> page,
        ImageUrlService imageUrls) =>
        new(
            page.Items.Select(e => e.ToResponseDto(imageUrls)).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount,
            page.TotalPages);
}
