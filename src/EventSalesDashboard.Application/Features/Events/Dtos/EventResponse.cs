namespace EventSalesDashboard.Application.Features.Events.Dtos;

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
