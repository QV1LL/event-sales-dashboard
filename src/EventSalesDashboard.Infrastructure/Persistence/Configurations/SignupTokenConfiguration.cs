using EventSalesDashboard.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventSalesDashboard.Infrastructure.Persistence.Configurations;

public class SignupTokenConfiguration : IEntityTypeConfiguration<SignupToken>
{
  public void Configure(EntityTypeBuilder<SignupToken> builder)
  {
    builder.HasKey(t => t.Id);

    builder.Property(t => t.Email)
        .IsRequired()
        .HasMaxLength(256);

    builder.HasIndex(t => t.Email);

    builder.Property(t => t.TokenHash)
        .IsRequired()
        .HasMaxLength(64);

    builder.HasIndex(t => t.TokenHash)
        .IsUnique();

    builder.Property(t => t.ExpiresAt)
        .IsRequired();

    builder.Property(t => t.ConsumedAt)
        .IsRequired(false);
  }
}
