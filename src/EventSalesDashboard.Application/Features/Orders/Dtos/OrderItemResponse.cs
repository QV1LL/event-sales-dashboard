namespace EventSalesDashboard.Application.Features.Orders.Dtos;

public sealed record OrderItemResponse(
    Guid Id,
    Guid TicketId,
    Guid EventId,
    string TicketCode,
    decimal PriceOnAdd,
    int Quantity,
    decimal LineTotal);
