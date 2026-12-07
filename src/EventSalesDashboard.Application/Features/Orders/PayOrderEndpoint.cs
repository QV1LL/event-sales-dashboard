using System.Security.Claims;
using EventSalesDashboard.Application.Features.Orders.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EventSalesDashboard.Application.Features.Orders;

public static class PayOrderEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid orderId,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var order = await OrderEndpointHelpers.FindOrderAsync(
        orderId,
        dbContext,
        cancellationToken);

    if (order is null)
      return ProblemExtension.NotFound(
          "Order not found",
          $"Order with id {orderId} not found");

    if (order.CustomerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot modify not owned order",
          $"User is not owner of {orderId} order.");

    var payResult = order.Pay();

    if (payResult.IsFailed)
      return ProblemExtension.Conflict(
          "Invalid order state",
          string.Join(" ", payResult.Errors.Select(e => e.Message)));

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(order.ToResponseDto());
  }
}
