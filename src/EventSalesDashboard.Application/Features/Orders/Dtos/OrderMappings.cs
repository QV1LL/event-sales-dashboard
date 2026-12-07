using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Core.Entities;

namespace EventSalesDashboard.Application.Features.Orders.Dtos;

public static class OrderMappings
{
    public static OrderResponse ToResponseDto(this Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.PurchasedAt,
            order.CreatedAt,
            order.Items.Sum(i => i.PriceOnAdd * i.Quantity),
            order.Items.Select(i => i.ToResponseDto()).ToList());

    public static OrderItemResponse ToResponseDto(this OrderItem item) =>
        new(
            item.Id,
            item.TicketId,
            item.Ticket.TargetEventId,
            item.Ticket.TicketCode,
            item.PriceOnAdd,
            item.Quantity,
            item.PriceOnAdd * item.Quantity);

    public static PagedResponse<OrderResponse> ToResponseDto(
        this PagedResponse<Order> page) =>
        new(
            page.Items.Select(o => o.ToResponseDto()).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount,
            page.TotalPages);
}
