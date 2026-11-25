using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class IntegrationConnectionConfiguration : IEntityTypeConfiguration<IntegrationConnection>
{
    public void Configure(EntityTypeBuilder<IntegrationConnection> builder)
    {
        builder.ToTable("crm_integration_connections");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Provider)
            .IsRequired();

        builder.Property(c => c.WebhookToken)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(c => c.BaseUrl)
            .HasMaxLength(500);

        builder.Property(c => c.ApiKeyOrSecret)
            .HasMaxLength(1000);

        builder.Property(c => c.ConfigJson)
            .HasColumnType("text");

        builder.Property(c => c.Status)
            .IsRequired();

        builder.Property(c => c.LastErrorMessage)
            .HasMaxLength(2000);

        builder.HasIndex(c => c.WebhookToken)
            .IsUnique();

        builder.HasIndex(c => new { c.TenantId, c.Provider });
    }
}

public class WebhookEventLogConfiguration : IEntityTypeConfiguration<WebhookEventLog>
{
    public void Configure(EntityTypeBuilder<WebhookEventLog> builder)
    {
        builder.ToTable("crm_webhook_event_logs");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.IntegrationConnectionId)
            .IsRequired();

        builder.Property(w => w.EventType)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(w => w.Payload)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(w => w.Processed)
            .IsRequired();

        builder.Property(w => w.ErrorMessage)
            .HasMaxLength(2000);

        builder.HasIndex(w => new { w.TenantId, w.IntegrationConnectionId });
        builder.HasIndex(w => new { w.TenantId, w.CreatedAtUtc });
    }
}
