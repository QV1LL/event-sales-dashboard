using System.Security.Claims;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Tickets;

public static class DeleteTicketEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid ticketId,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var ticket = await dbContext.Tickets
      .Include(t => t.TargetEvent)
      .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

    if (ticket is null)
      return ProblemExtension.NotFound(
          "Ticket not found",
          $"Ticket with id {ticketId} not found");

    if (ticket.TargetEvent.OwnerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot delete not owned ticket",
          $"User is not owner of {ticket.TargetEventId} event.");

    var isUsed = await dbContext.Set<OrderItem>()
      .AnyAsync(i => i.TicketId == ticketId, cancellationToken);

    if (isUsed)
      return ProblemExtension.Conflict(
          "Ticket is in use",
          "Cannot delete a ticket that is referenced by an order");

    ticket.SoftDelete();
    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.NoContent();
  }
}
