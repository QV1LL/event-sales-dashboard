using System.Security.Claims;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventSalesDashboard.Application.Features.Events;

public static class AddEventEndpoint
{
  public record Request(
      string Title,
      string Description,
      string Category,
      string Location,
      DateTimeOffset BeginAt,
      DateTimeOffset? EndAt);
  public record Response(
      Guid Id,
      string Title,
      string Description,
      string Category,
      string Location,
      DateTimeOffset BeginAt,
      DateTimeOffset? EndAt);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      ClaimsPrincipal claims,
      UserManager<User> userManager,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken
      )
  {
    var user = await userManager.GetUserAsync(claims);

    if (user is null)
      return Results.Problem(
        title: "User is unauthorized",
        statusCode: StatusCodes.Status401Unauthorized);

    var eventResult = Event.Create(
        title: request.Title,
        description: request.Description,
        category: request.Category,
        location: request.Location,
        beginAt: request.BeginAt,
        endAt: request.EndAt,
        owner: user);

    if (eventResult.IsFailed)
      return ProblemExtension.ValidationProblem(
          "Event validation failed",
          eventResult.Errors);

    var eventEntity = eventResult.Value;

    await dbContext.Events.AddAsync(eventEntity, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Created(
        $"/api/events/{eventEntity.Id}",
        new Response(
          Id: eventEntity.Id,
          Title: eventEntity.Title,
          Description: eventEntity.Description,
          Category: eventEntity.Category,
          Location: eventEntity.Location,
          BeginAt: eventEntity.BeginAt,
          EndAt: eventEntity.EndAt));
  }
}
