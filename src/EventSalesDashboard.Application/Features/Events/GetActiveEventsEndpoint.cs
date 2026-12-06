using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Events;

public static class GetActiveEventsEndpoint
{
  public static async Task<IResult> HandleAsync(
      [AsParameters] PaginationRequest pagination,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (pagination.Validate() is { } validationError)
      return validationError;

    var response = await dbContext.Events
        .AsNoTracking()
        .Where(e => e.BeginAt > DateTimeOffset.UtcNow)
        .OrderBy(e => e.BeginAt)
        .ThenBy(e => e.Id)
        .Select(EventMappings.ToResponse)
        .ToPagedResponseAsync(pagination, cancellationToken);

    return Results.Ok(response);
  }
}
