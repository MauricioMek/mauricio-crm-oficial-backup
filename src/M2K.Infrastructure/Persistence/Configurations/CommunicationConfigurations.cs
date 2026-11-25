using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CommunicationMessageConfiguration : IEntityTypeConfiguration<CommunicationMessage>
{
    public void Configure(EntityTypeBuilder<CommunicationMessage> builder)
    {
        builder.ToTable("crm_communication_messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Channel)
            .IsRequired();

        builder.Property(m => m.Direction)
            .IsRequired();

        builder.Property(m => m.Status)
            .IsRequired();

        builder.Property(m => m.Sender)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(m => m.Recipient)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(m => m.Subject)
            .HasMaxLength(300);

        builder.Property(m => m.Body)
            .IsRequired()
            .HasMaxLength(10000);

        builder.HasIndex(m => new { m.TenantId, m.Channel, m.CreatedAtUtc });
        builder.HasIndex(m => new { m.TenantId, m.ContactId });
        builder.HasIndex(m => new { m.TenantId, m.LeadId });
    }
}

public class MessageTemplateConfiguration : IEntityTypeConfiguration<MessageTemplate>
{
    public void Configure(EntityTypeBuilder<MessageTemplate> builder)
    {
        builder.ToTable("crm_message_templates");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(t => t.Channel)
            .IsRequired();

        builder.Property(t => t.Subject)
            .HasMaxLength(300);

        builder.Property(t => t.Content)
            .IsRequired()
            .HasMaxLength(10000);

        builder.Property(t => t.Category)
            .HasMaxLength(100);

        builder.HasIndex(t => new { t.TenantId, t.Channel, t.Name })
            .IsUnique();
    }
}
