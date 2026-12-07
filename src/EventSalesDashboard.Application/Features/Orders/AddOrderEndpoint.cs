using System.Security.Claims;
using EventSalesDashboard.Application.Features.Orders.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Orders;

public static class AddOrderEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromBody] AddOrderRequest request,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var user = await dbContext.Users
      .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    if (user is null)
      return ProblemExtension.Unauthorized("Invalid user credentials");

    if (request.Items is null || request.Items.Count == 0)
      return ProblemExtension.ValidationProblem(
          "Order validation failed",
          ["Order must contain at least one item"]);

    if (request.Items.Any(i => i.Quantity <= 0))
      return ProblemExtension.ValidationProblem(
          "Order validation failed",
          ["Quantity must be greater than zero"]);

    var quantities = request.Items
      .GroupBy(i => i.TicketId)
      .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

    var ticketIds = quantities.Keys.ToList();

    var tickets = await dbContext.Tickets
      .Include(t => t.TargetEvent)
      .Where(t => ticketIds.Contains(t.Id))
      .ToListAsync(cancellationToken);

    var missingTicketIds = ticketIds
      .Except(tickets.Select(t => t.Id))
      .ToList();

    if (missingTicketIds.Count > 0)
      return ProblemExtension.NotFound(
          "Ticket not found",
          $"Ticket(s) with id {string.Join(", ", missingTicketIds)} not found");

    var orderResult = Order.Create(user);

    if (orderResult.IsFailed)
      return ProblemExtension.ValidationProblem("Order validation failed", orderResult.Errors);

    var order = orderResult.Value;

    dbContext.Orders.Add(order);

    foreach (var (ticketId, quantity) in quantities)
    {
      var ticket = tickets.First(t => t.Id == ticketId);
      var addResult = order.AddItem(ticket, quantity);

      if (addResult.IsFailed)
        return ProblemExtension.Conflict(
            "Order cannot be created",
            string.Join(" ", addResult.Errors.Select(e => e.Message)));
    }

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Created(
        $"/api/orders/{order.Id}",
        order.ToResponseDto());
  }
}
