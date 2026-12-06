using System.Security.Claims;
using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Application.Features.Events;

public static class GetUserEventsEndpoint
{
  public static async Task<IResult> HandleAsync(
      [AsParameters] PaginationRequest pagination,
      ClaimsPrincipal principal,
      IOptions<S3Options> options,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (pagination.Validate() is { } validationError)
      return validationError;

    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var response = await dbContext.Events
        .AsNoTracking()
        .Where(e => e.OwnerId == userId)
        .OrderByDescending(e => e.BeginAt)
        .ThenBy(e => e.Id)
        .Select(EventMappings.ToResponse(options.Value.Endpoint))
        .ToPagedResponseAsync(pagination, cancellationToken);

    return Results.Ok(response);
  }
}
