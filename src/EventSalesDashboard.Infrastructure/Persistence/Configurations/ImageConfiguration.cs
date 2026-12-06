using EventSalesDashboard.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventSalesDashboard.Infrastructure.Persistence.Configurations;

public class ImageConfiguration : IEntityTypeConfiguration<Image>
{
  public void Configure(EntityTypeBuilder<Image> builder)
  {
    builder.HasKey(i => i.Id);

    builder.Property(i => i.StorageId)
        .IsRequired()
        .HasMaxLength(32);

    builder.HasIndex(i => i.StorageId)
        .IsUnique();

    builder.Property(i => i.Width)
        .IsRequired();

    builder.Property(i => i.Height)
        .IsRequired();

    builder.Property(i => i.CreatedAt)
        .IsRequired();

    builder.HasOne(i => i.Owner)
        .WithMany()
        .HasForeignKey(i => i.OwnerId)
        .OnDelete(DeleteBehavior.Cascade);
  }
}
