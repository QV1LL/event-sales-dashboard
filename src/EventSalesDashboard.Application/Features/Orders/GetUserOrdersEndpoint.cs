using System.Security.Claims;
using EventSalesDashboard.Application.Dtos;
using EventSalesDashboard.Application.Features.Orders.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Orders;

public static class GetUserOrdersEndpoint
{
  public static async Task<IResult> HandleAsync(
      [AsParameters] PaginationRequest pagination,
      ClaimsPrincipal principal,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (pagination.Validate() is { } validationError)
      return validationError;

    var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(rawUserId, out var userId))
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var page = await dbContext.Orders
        .IgnoreQueryFilters()
        .AsNoTracking()
        .Include(o => o.Items)
        .ThenInclude(i => i.Ticket)
        .Where(o => o.CustomerId == userId && o.DeletedAt == null)
        .OrderByDescending(o => o.CreatedAt)
        .ThenBy(o => o.Id)
        .ToPagedResponseAsync(pagination, cancellationToken);

    return Results.Ok(page.ToResponseDto());
  }
}
