namespace EventSalesDashboard.Application.Features.Events.Dtos;

public sealed record AddEventResponse(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string Location,
    DateTimeOffset BeginAt,
    DateTimeOffset? EndAt);
