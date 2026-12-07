using System.Security.Claims;
using Amazon.S3;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Application.Features.Events;

public static class UpdateEventEndpoint
{
  public record Request(
      string? Title,
      string? Description,
      string? Category,
      string? Location,
      DateTimeOffset? BeginAt,
      DateTimeOffset? EndAt);

  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid eventId,
      [FromBody] Request request,
      IOptions<S3Options> options,
      IAmazonS3 s3,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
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

    var result = eventEntity.Update(
        request.Title,
        request.Description,
        request.Category,
        request.Location,
        request.BeginAt,
        request.EndAt);

    if (result.IsFailed)
      return ProblemExtension.ValidationProblem(
          "Error while update event",
          result.Errors);

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(eventEntity.ToResponseDto(new ImageUrlService(s3, options)));
  }
}
