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

public static class GetEventByIdEndpoint
{
  public static async Task<IResult> HandleAsync(
      [FromRoute] Guid id,
      IOptions<S3Options> options,
      IAmazonS3 s3,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken
      )
  {
    var eventEntity = await dbContext.Events
      .AsNoTracking()
      .Include(e => e.Image)
      .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    if (eventEntity is null)
      return ProblemExtension.NotFound(
          "Event not found",
          $"Event with it {id} not found");

    return Results.Ok(eventEntity.ToResponseDto(new ImageUrlService(s3, options)));
  }
}
