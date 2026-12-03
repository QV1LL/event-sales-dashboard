using EventSalesDashboard.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Infrastructure.Persistence;

public class EventSalesDashboardContext(DbContextOptions<EventSalesDashboardContext> options)
  : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);
    builder.ApplyConfigurationsFromAssembly(typeof(EventSalesDashboardContext).Assembly);
  }
}
