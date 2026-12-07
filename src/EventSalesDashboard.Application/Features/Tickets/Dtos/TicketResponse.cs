namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public sealed record TicketResponse(
    Guid Id,
    string Title,
    Guid TargetEventId,
    decimal Price,
    string Code,
    int Stock);
