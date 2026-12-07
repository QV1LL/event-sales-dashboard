using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Tickets.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Tickets;

public static class GetTicketsByEvent
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid eventId,
      [AsParameters] PaginationRequest pagination,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (pagination.Validate() is { } validationError)
      return validationError;

    var eventExists = await dbContext.Events
      .AnyAsync(e => e.Id == eventId, cancellationToken);

    if (!eventExists)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with id {eventId} not found");

    var page = await dbContext.Tickets
      .AsNoTracking()
      .Where(t => t.TargetEventId == eventId)
      .OrderByDescending(t => t.Price)
      .ThenBy(t => t.Id)
      .ToPagedResponseAsync(pagination, cancellationToken);

    return Results.Ok(page.ToResponseDto());
  }
}
