using System.Linq.Expressions;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Core.Enums;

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
    public static Expression<Func<Event, EventResponse>> ToResponse(string cdnBase) =>
        e => new EventResponse(
            e.Id,
            e.Title,
            e.Description,
            e.Category,
            e.Location,
            e.BeginAt,
            e.EndAt,
            e.Organizers,
            e.Image.ToDto(cdnBase));

    public static EventResponse ToResponseDto(this Event e, string cdnBase) =>
        new(
            e.Id,
            e.Title,
            e.Description,
            e.Category,
            e.Location,
            e.BeginAt,
            e.EndAt,
            e.Organizers,
            e.Image.ToDto(cdnBase));

    public static ImageDto? ToDto(this Image? image, string cdnBase) =>
        image is null
            ? null
            : new ImageDto(
                image.GetUrl(cdnBase, ImageVariant.Thumb),
                image.GetUrl(cdnBase, ImageVariant.Md),
                image.GetUrl(cdnBase, ImageVariant.Lg),
                image.Width,
                image.Height);
}
