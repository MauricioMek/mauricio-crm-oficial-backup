using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class CrmFormConfiguration : IEntityTypeConfiguration<CrmForm>
{
    public void Configure(EntityTypeBuilder<CrmForm> builder)
    {
        builder.ToTable("crm_forms");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.TenantId).IsRequired();
        builder.Property(f => f.Title).HasMaxLength(200).IsRequired();
        builder.Property(f => f.Slug).HasMaxLength(150).IsRequired();
        builder.Property(f => f.PublicToken).HasMaxLength(64).IsRequired();
        builder.Property(f => f.IsActive).IsRequired();
        builder.Property(f => f.TargetPipelineId);
        builder.Property(f => f.TargetStageId);
        builder.Property(f => f.FieldsJson).HasColumnType("text").IsRequired();
        builder.Property(f => f.SubmissionsCount).IsRequired();

        builder.Property(f => f.CreatedBy).HasMaxLength(256);
        builder.Property(f => f.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(f => f.TenantId);
        builder.HasIndex(f => f.PublicToken).IsUnique();
        builder.HasIndex(f => new { f.TenantId, f.Slug });
    }
}

public sealed class FormSubmissionConfiguration : IEntityTypeConfiguration<FormSubmission>
{
    public void Configure(EntityTypeBuilder<FormSubmission> builder)
    {
        builder.ToTable("crm_form_submissions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.FormId).IsRequired();
        builder.Property(s => s.SubmittedAtUtc).IsRequired();
        builder.Property(s => s.PayloadJson).HasColumnType("text").IsRequired();
        builder.Property(s => s.CreatedLeadId);

        builder.Property(s => s.CreatedBy).HasMaxLength(256);
        builder.Property(s => s.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(s => s.TenantId);
        builder.HasIndex(s => new { s.TenantId, s.FormId });
        builder.HasIndex(s => new { s.TenantId, s.SubmittedAtUtc });
    }
}
