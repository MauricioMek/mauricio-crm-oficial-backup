using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class TenantMessageUsageConfiguration : IEntityTypeConfiguration<TenantMessageUsage>
{
    public void Configure(EntityTypeBuilder<TenantMessageUsage> builder)
    {
        builder.ToTable("tenant_message_usage");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Period).HasMaxLength(7).IsRequired();
        builder.Property(x => x.MessageCount).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.Period }).IsUnique();
    }
}
