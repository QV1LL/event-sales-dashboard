namespace EventSalesDashboard.Application.Features.Orders.Dtos;

public sealed record AddOrderItemRequest(
    Guid TicketId,
    int Quantity);
