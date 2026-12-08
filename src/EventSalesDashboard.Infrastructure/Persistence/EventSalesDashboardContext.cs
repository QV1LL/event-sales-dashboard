using System.Linq.Expressions;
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
  public DbSet<OrderItem> OrderItems => Set<OrderItem>();
  public DbSet<Order> Orders => Set<Order>();
  public DbSet<Image> Images => Set<Image>();
  public DbSet<Ticket> Tickets => Set<Ticket>();
  public DbSet<Event> Events => Set<Event>();
  public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
  public DbSet<SignupToken> SignupTokens => Set<SignupToken>();

  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);
    builder.ApplyConfigurationsFromAssembly(typeof(EventSalesDashboardContext).Assembly);
    ApplySoftDeleteQueryFilters(builder);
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

  public override int SaveChanges(bool acceptAllChangesOnSuccess)
  {
    ApplySoftDelete();
    return base.SaveChanges(acceptAllChangesOnSuccess);
  }

  public override Task<int> SaveChangesAsync(
      bool acceptAllChangesOnSuccess,
      CancellationToken cancellationToken = default)
  {
    ApplySoftDelete();
    return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
  }

  private static void ApplySoftDeleteQueryFilters(ModelBuilder builder)
  {
    foreach (var entityType in builder.Model.GetEntityTypes())
    {
      var clrType = entityType.ClrType;

      if (!typeof(BaseEntity).IsAssignableFrom(clrType))
        continue;

      var parameter = Expression.Parameter(clrType, "entity");
      var deletedAt = Expression.Property(parameter, nameof(BaseEntity.DeletedAt));
      var filter = Expression.Lambda(
          Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTimeOffset?))),
          parameter);

      builder.Entity(clrType).HasQueryFilter(filter);
    }
  }

  private void ApplySoftDelete()
  {
    foreach (var entry in ChangeTracker.Entries<BaseEntity>())
    {
      if (entry.State != EntityState.Deleted || entry.Entity is Image)
        continue;

      entry.State = EntityState.Unchanged;
      entry.Entity.SoftDelete();
      entry.Property(nameof(BaseEntity.DeletedAt)).IsModified = true;
    }
  }
}
