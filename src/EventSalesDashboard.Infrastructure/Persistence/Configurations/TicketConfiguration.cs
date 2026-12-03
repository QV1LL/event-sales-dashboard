using EventSalesDashboard.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventSalesDashboard.Infrastructure.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
  public void Configure(EntityTypeBuilder<Ticket> builder)
  {
    builder.HasKey(t => t.Id);

    builder.Property(t => t.TicketCode)
        .IsRequired()
        .HasMaxLength(64);

    builder.HasIndex(t => t.TicketCode)
        .IsUnique();

    builder.Property(t => t.Stock)
        .IsRequired();

    builder.Property(t => t.CreatedAt)
        .IsRequired();

    builder.HasOne(t => t.TargetEvent)
        .WithMany()
        .HasForeignKey(t => t.TargetEventId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(t => t.Order)
        .WithMany()
        .HasForeignKey(t => t.OrderId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.HasOne(t => t.Owner)
        .WithMany()
        .HasForeignKey(t => t.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);
  }
}
