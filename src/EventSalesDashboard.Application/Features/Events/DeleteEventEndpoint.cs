using System.Security.Claims;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Events;

public static class DeleteEventEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid eventId,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var eventEntity = await dbContext.Events
      .Include(e => e.Tickets)
      .Include(e => e.Image)
      .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with id {eventId} not found");

    if (eventEntity.OwnerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot delete not owned event",
          $"User is not owner of {eventId} event.");

    eventEntity.SoftDelete();

    foreach (var ticket in eventEntity.Tickets)
      ticket.SoftDelete();

    eventEntity.Image?.SoftDelete();

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.NoContent();
  }
}
