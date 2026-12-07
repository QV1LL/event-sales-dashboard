namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public record AddTicketRequest(
    Guid TargetEventId,
    decimal Price,
    int Stock);
