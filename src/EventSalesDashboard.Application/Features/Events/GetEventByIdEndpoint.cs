using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Events;

public static class GetEventByIdEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid id,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken
      )
  {
    var eventEntity = await dbContext.Events
      .AsNoTracking()
      .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with it {id} not found");

    return Results.Ok(new EventResponse(
          Id: eventEntity.Id,
          Title: eventEntity.Title,
          Description: eventEntity.Description,
          Category: eventEntity.Category,
          Location: eventEntity.Location,
          BeginAt: eventEntity.BeginAt,
          Organizers: eventEntity.Organizers));
  }
}
