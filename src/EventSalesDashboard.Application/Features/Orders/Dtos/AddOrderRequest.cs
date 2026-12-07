namespace EventSalesDashboard.Application.Features.Orders.Dtos;

public sealed record AddOrderRequest(
    List<AddOrderItemRequest> Items);
