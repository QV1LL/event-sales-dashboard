using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence.Converters;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Infrastructure.Persistence;

public class EventSalesDashboardContext(DbContextOptions<EventSalesDashboardContext> options)
  : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
  public DbSet<Event> Events => Set<Event>();
  public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);
    builder.ApplyConfigurationsFromAssembly(typeof(EventSalesDashboardContext).Assembly);
  }

  protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
  {
    base.ConfigureConventions(configurationBuilder);

    configurationBuilder
        .Properties<DateTimeOffset>()
        .HaveConversion<UtcDateTimeOffsetConverter>();

    configurationBuilder
        .Properties<DateTimeOffset?>()
        .HaveConversion<NullableUtcDateTimeOffsetConverter>();
  }
}
