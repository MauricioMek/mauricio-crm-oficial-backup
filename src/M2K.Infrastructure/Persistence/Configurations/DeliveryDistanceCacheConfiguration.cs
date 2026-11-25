using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class DeliveryDistanceCacheConfiguration : IEntityTypeConfiguration<DeliveryDistanceCache>
{
    public void Configure(EntityTypeBuilder<DeliveryDistanceCache> builder)
    {
        builder.ToTable("delivery_distance_cache");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OriginZipCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.DestinationZipCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.DistanceKm).HasPrecision(8, 2);
        builder.HasIndex(x => new { x.TenantId, x.OriginZipCode, x.DestinationZipCode }).IsUnique();
        builder.HasIndex(x => x.TenantId);
    }
}
