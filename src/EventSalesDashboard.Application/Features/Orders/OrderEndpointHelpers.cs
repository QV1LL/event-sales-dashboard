using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Orders;

internal static class OrderEndpointHelpers
{
  public static Task<Order?> FindOrderAsync(
      Guid orderId,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken,
      bool asNoTracking = false)
  {
    var query = dbContext.Orders
        .IgnoreQueryFilters()
        .Include(o => o.Items)
        .ThenInclude(i => i.Ticket)
        .Where(o => o.Id == orderId && o.DeletedAt == null);

    return asNoTracking
        ? query.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
        : query.FirstOrDefaultAsync(cancellationToken);
  }
}
