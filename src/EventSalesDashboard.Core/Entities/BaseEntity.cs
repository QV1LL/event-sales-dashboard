namespace EventSalesDashboard.Core.Entities;

public abstract class BaseEntity
{
  public Guid Id { get; protected set; }
  public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.Now;
  public DateTimeOffset? UpdatedAt { get; protected set; }
  public DateTimeOffset? DeletedAt { get; protected set; }

  public bool IsDeleted => DeletedAt is not null;

  public void SoftDelete() => DeletedAt ??= DateTimeOffset.UtcNow;
}
