namespace EventSalesDashboard.Application.Features.Orders.Dtos;

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string Status,
    DateTimeOffset? PurchasedAt,
    DateTimeOffset CreatedAt,
    decimal Total,
    List<OrderItemResponse> Items);
