namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public sealed record UpdateTicketRequest(
    string? Title,
    decimal? Price,
    int? Stock);
