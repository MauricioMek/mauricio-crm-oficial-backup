using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.ToTable("opportunities");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.TenantId).IsRequired();
        builder.Property(o => o.PipelineId).IsRequired();
        builder.Property(o => o.PipelineStageId).IsRequired();
        builder.Property(o => o.Name).HasMaxLength(200).IsRequired();

        builder.Property(o => o.Amount).HasPrecision(18, 2).HasColumnName("amount").IsRequired();
        builder.Property(o => o.Currency).HasMaxLength(3).HasColumnName("currency").IsRequired();
        builder.Ignore(o => o.Value);

        builder.Property(o => o.Status).HasConversion<int>().IsRequired();

        builder.Property(o => o.LeadId);
        builder.Property(o => o.ContactId);
        builder.Property(o => o.OrganizationId);

        builder.Property(o => o.CreatedBy).HasMaxLength(256);
        builder.Property(o => o.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(o => o.TenantId);
        builder.HasIndex(o => new { o.TenantId, o.Status });
        builder.HasIndex(o => new { o.TenantId, o.PipelineId, o.PipelineStageId });
        builder.HasIndex(o => new { o.TenantId, o.ContactId });
        builder.HasIndex(o => new { o.TenantId, o.OrganizationId });
    }
}
