using EventSalesDashboard.Application.Features.Tickets.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Tickets;

public static class GetTicketByIdEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid ticketId,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    var ticket = await dbContext.Tickets
      .AsNoTracking()
      .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

    if (ticket is null)
      return ProblemExtension.NotFound(
          "Ticket not found",
          $"Ticket with id {ticketId} not found");

    return Results.Ok(ticket.ToResponseDto());
  }
}
