using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Core.Entities;

namespace EventSalesDashboard.Application.Features.Tickets.Dtos;

public static class TicketMappings
{
    public static TicketResponse ToResponseDto(this Ticket ticket) =>
        new(
            ticket.Id,
            ticket.Title,
            ticket.TargetEventId,
            ticket.Price,
            ticket.TicketCode,
            ticket.Stock);

    public static PagedResponse<TicketResponse> ToResponseDto(
        this PagedResponse<Ticket> page) =>
        new(
            page.Items.Select(t => t.ToResponseDto()).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount,
            page.TotalPages);
}
