using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class CrmTaskConfiguration : IEntityTypeConfiguration<CrmTask>
{
    public void Configure(EntityTypeBuilder<CrmTask> builder)
    {
        builder.ToTable("crm_tasks");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Description).HasColumnType("text");
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.Priority).HasConversion<int>().IsRequired();
        builder.Property(t => t.DueAt).IsRequired();
        builder.Property(t => t.AssignedToId);
        builder.Property(t => t.CompletedAt);

        builder.Property(t => t.LeadId);
        builder.Property(t => t.ContactId);
        builder.Property(t => t.OpportunityId);
        builder.Property(t => t.OrganizationId);

        builder.Property(t => t.CreatedBy).HasMaxLength(256);
        builder.Property(t => t.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(t => t.TenantId);
        builder.HasIndex(t => new { t.TenantId, t.Status });
        builder.HasIndex(t => new { t.TenantId, t.AssignedToId });
        builder.HasIndex(t => new { t.TenantId, t.DueAt });
    }
}

public sealed class CalendarEventConfiguration : IEntityTypeConfiguration<CalendarEvent>
{
    public void Configure(EntityTypeBuilder<CalendarEvent> builder)
    {
        builder.ToTable("calendar_events");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasColumnType("text");
        builder.Property(e => e.Type).HasConversion<int>().IsRequired();
        builder.Property(e => e.StartAt).IsRequired();
        builder.Property(e => e.EndAt).IsRequired();
        builder.Property(e => e.OrganizerId);
        builder.Property(e => e.IsCancelled).IsRequired();

        builder.Property(e => e.LeadId);
        builder.Property(e => e.ContactId);
        builder.Property(e => e.OpportunityId);
        builder.Property(e => e.OrganizationId);

        builder.Property(e => e.CreatedBy).HasMaxLength(256);
        builder.Property(e => e.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(e => e.TenantId);
        builder.HasIndex(e => new { e.TenantId, e.StartAt, e.EndAt });
        builder.HasIndex(e => new { e.TenantId, e.OrganizerId });
    }
}
