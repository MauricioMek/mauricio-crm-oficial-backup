using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class AiInteractionLogConfiguration : IEntityTypeConfiguration<AiInteractionLog>
{
    public void Configure(EntityTypeBuilder<AiInteractionLog> builder)
    {
        builder.ToTable("crm_ai_interaction_logs");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Feature)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.Prompt)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(l => l.Response)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(l => l.TokensUsed)
            .IsRequired();

        builder.Property(l => l.LatencyMs)
            .IsRequired();

        builder.HasIndex(l => new { l.TenantId, l.Feature, l.CreatedAtUtc });
        builder.HasIndex(l => new { l.TenantId, l.LeadId });
        builder.HasIndex(l => new { l.TenantId, l.ContactId });
    }
}
