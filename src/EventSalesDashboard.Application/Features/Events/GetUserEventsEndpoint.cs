using Amazon.S3;
using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace EventSalesDashboard.Application.Features.Events;

public static class GetUserEventsEndpoint
{
  public static async Task<IResult> HandleAsync(
      [AsParameters] PaginationRequest pagination,
      ClaimsPrincipal principal,
      IOptions<S3Options> options,
      IAmazonS3 s3,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (pagination.Validate() is { } validationError)
      return validationError;

    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var page = await dbContext.Events
        .AsNoTracking()
        .Include(e => e.Image)
        .Where(e => e.OwnerId == userId)
        .OrderByDescending(e => e.BeginAt)
        .ThenBy(e => e.Id)
        .ToPagedResponseAsync(pagination, cancellationToken);

    return Results.Ok(page.ToResponseDto(new ImageUrlService(s3, options)));
  }
}
