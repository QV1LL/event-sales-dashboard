using System.Security.Claims;
using EventSalesDashboard.Application.Features.Tickets.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Tickets;

public static class AddTicketEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromBody] AddTicketRequest request,
      EventSalesDashboardContext dbContext,
      ClaimsPrincipal principal,
      CancellationToken cancellationToken)
  {
    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var eventEntity = await dbContext.Events
      .FirstOrDefaultAsync(e => e.Id == request.TargetEventId, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with id {request.TargetEventId} not found");

    if (eventEntity.OwnerId != userId)
      return ProblemExtension.Forbidden(
          "Cannot add ticket to not owned event",
          $"User is not owner of {eventEntity.Id} event.");

    var ticketResult = Ticket.Create(
        title: request.Title,
        price: request.Price,
        targetEvent: eventEntity,
        stock: request.Stock);

    if (ticketResult.IsFailed)
      return ProblemExtension.ValidationProblem(
          "Ticket validation failed",
          ticketResult.Errors);

    var ticket = ticketResult.Value;

    await dbContext.Tickets.AddAsync(ticket, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Created(
        $"/api/tickets/{ticket.Id}",
        ticket.ToResponseDto());
  }
}
