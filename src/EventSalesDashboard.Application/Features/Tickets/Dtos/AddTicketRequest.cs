namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public record AddTicketRequest(
    string Title,
    Guid TargetEventId,
    decimal Price,
    int Stock);
