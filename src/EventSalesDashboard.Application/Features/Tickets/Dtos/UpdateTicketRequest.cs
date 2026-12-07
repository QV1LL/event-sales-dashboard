namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public sealed record UpdateTicketRequest(
    decimal? Price,
    int? Stock);
