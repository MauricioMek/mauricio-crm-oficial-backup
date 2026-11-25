using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CrmOutboxMessageConfiguration : IEntityTypeConfiguration<CrmOutboxMessage>
{
    public void Configure(EntityTypeBuilder<CrmOutboxMessage> builder)
    {
        builder.ToTable("crm_outbox_messages");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.EventType)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(o => o.Payload)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(o => o.Status)
            .IsRequired();

        builder.Property(o => o.RetryCount)
            .IsRequired();

        builder.Property(o => o.LastError)
            .HasMaxLength(2000);

        builder.HasIndex(o => new { o.TenantId, o.Status, o.CreatedAtUtc });
    }
}

public class AutomationRuleConfiguration : IEntityTypeConfiguration<AutomationRule>
{
    public void Configure(EntityTypeBuilder<AutomationRule> builder)
    {
        builder.ToTable("crm_automation_rules");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(r => r.TriggerEvent)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(r => r.ConditionJson)
            .HasColumnType("text");

        builder.Property(r => r.ActionType)
            .IsRequired();

        builder.Property(r => r.ActionConfigJson)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(r => r.IsEnabled)
            .IsRequired();

        builder.HasIndex(r => new { r.TenantId, r.TriggerEvent, r.IsEnabled });
    }
}
