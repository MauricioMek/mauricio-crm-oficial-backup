using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.ToTable("activities");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.Type).HasConversion<int>().IsRequired();
        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Description).HasColumnType("text");
        builder.Property(a => a.OccurredAt).IsRequired();

        builder.Property(a => a.LeadId);
        builder.Property(a => a.ContactId);
        builder.Property(a => a.OpportunityId);
        builder.Property(a => a.OrganizationId);

        builder.Property(a => a.CreatedBy).HasMaxLength(256);
        builder.Property(a => a.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(a => a.TenantId);
        builder.HasIndex(a => new { a.TenantId, a.LeadId });
        builder.HasIndex(a => new { a.TenantId, a.ContactId });
        builder.HasIndex(a => new { a.TenantId, a.OpportunityId });
        builder.HasIndex(a => new { a.TenantId, a.OrganizationId });
        builder.HasIndex(a => new { a.TenantId, a.OccurredAt });
    }
}
