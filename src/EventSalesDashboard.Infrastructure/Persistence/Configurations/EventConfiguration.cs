using EventSalesDashboard.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EventSalesDashboard.Infrastructure.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Location)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(e => e.BeginAt)
            .IsRequired();

        builder.Property(e => e.EndAt)
            .IsRequired(false);

        builder.HasOne(e => e.Image)
            .WithOne()
            .HasForeignKey<Event>(e => e.ImageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Owner)
            .WithMany()
            .HasForeignKey(e => e.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.Tickets)
            .WithOne(t => t.TargetEvent)
            .HasForeignKey(t => t.TargetEventId)
            .OnDelete(DeleteBehavior.Cascade);

        var converter = new ValueConverter<List<string>, string>(
            v => v == null || v.Count == 0
                ? string.Empty
                : string.Join(";", v),
            v => (string.IsNullOrEmpty(v) || v == "{}")
                ? new List<string>()
                : v.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList());

        var comparer = new ValueComparer<List<string>>(
            (c1, c2) => (c1 == null && c2 == null) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

        builder.Property(e => e.Organizers)
            .HasConversion(converter)
            .Metadata.SetValueComparer(comparer);
    }
}
