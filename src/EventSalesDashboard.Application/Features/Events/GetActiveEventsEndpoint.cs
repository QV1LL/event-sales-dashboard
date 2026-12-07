using Amazon.S3;
using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Events.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventSalesDashboard.Application.Features.Events;

public static class GetActiveEventsEndpoint
{
    public static async Task<IResult> HandleAsync(
        [AsParameters] PaginationRequest pagination,
        IOptions<S3Options> options,
        IAmazonS3 s3,
        EventSalesDashboardContext dbContext,
        CancellationToken cancellationToken)
    {
        if (pagination.Validate() is { } validationError)
            return validationError;

        var page = await dbContext.Events
            .AsNoTracking()
            .Include(e => e.Image)
            .Where(e => e.BeginAt > DateTimeOffset.UtcNow)
            .OrderBy(e => e.BeginAt)
            .ThenBy(e => e.Id)
            .ToPagedResponseAsync(pagination, cancellationToken);

        return Results.Ok(page.ToResponseDto(new ImageUrlService(s3, options)));
    }
}
