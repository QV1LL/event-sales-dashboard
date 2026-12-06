using EventSalesDashboard.Application.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Helpers;

public static class QueryablePaginationExtensions
{
  public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
      this IQueryable<T> query,
      PaginationRequest pagination,
      CancellationToken cancellationToken = default)
  {
    var totalCount = await query.CountAsync(cancellationToken);

    var items = await query
        .Skip((pagination.Page - 1) * pagination.PageSize)
        .Take(pagination.PageSize)
        .ToListAsync(cancellationToken);

    var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);

    return new PagedResponse<T>(
        Items: items,
        Page: pagination.Page,
        PageSize: pagination.PageSize,
        TotalCount: totalCount,
        TotalPages: totalPages);
  }
}
