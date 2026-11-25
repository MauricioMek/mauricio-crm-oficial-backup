using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CrmAttachmentConfiguration : IEntityTypeConfiguration<CrmAttachment>
{
    public void Configure(EntityTypeBuilder<CrmAttachment> builder)
    {
        builder.ToTable("crm_attachments");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(a => a.ContentType)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.FileSizeBytes)
            .IsRequired();

        builder.Property(a => a.StorageKey)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.Sha256Hash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(a => a.TargetEntityType)
            .HasMaxLength(100);

        builder.Property(a => a.Description)
            .HasMaxLength(1000);

        builder.HasIndex(a => new { a.TenantId, a.TargetEntityType, a.TargetEntityId });
        builder.HasIndex(a => new { a.TenantId, a.CreatedAtUtc });
    }
}
