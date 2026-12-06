using System.Security.Claims;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Core.Enums;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Events;

public static class DeleteEventImageEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid eventId,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      IBlobStorage storage,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var eventEntity = await dbContext.Events
      .Include(e => e.Image)
      .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with id {eventId} not found");

    if (eventEntity.OwnerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot modify not owned event",
          $"User is not owner of {eventId} event.");

    var image = eventEntity.Image;

    if (image is null)
      return ProblemExtension.NotFound(
          "Image not found",
          $"Event {eventId} has no image");

    eventEntity.RemoveImage();
    dbContext.Remove(image);
    await dbContext.SaveChangesAsync(cancellationToken);

    try
    {
      await storage.DeleteAsync(
          Enum.GetValues<ImageVariant>().Select(v => Image.KeyFor(image.StorageId, v)),
          CancellationToken.None);
    }
    catch { }

    return Results.NoContent();
  }
}
