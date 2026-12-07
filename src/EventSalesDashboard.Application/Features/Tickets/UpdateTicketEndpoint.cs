using System.Security.Claims;
using EventSalesDashboard.Application.Features.Tickets.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Tickets;

public static class UpdateTicketEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid ticketId,
      [FromBody] UpdateTicketRequest request,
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
          "Cannot modify not owned ticket",
          $"User is not owner of {ticket.TargetEventId} event.");

    var result = ticket.Update(request.Title, request.Price, request.Stock);

    if (result.IsFailed)
      return ProblemExtension.ValidationProblem(
          "Ticket validation failed",
          result.Errors);

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(ticket.ToResponseDto());
  }
}
