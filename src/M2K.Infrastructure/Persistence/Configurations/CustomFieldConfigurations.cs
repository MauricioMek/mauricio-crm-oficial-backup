using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CustomFieldDefinitionConfiguration : IEntityTypeConfiguration<CustomFieldDefinition>
{
    public void Configure(EntityTypeBuilder<CustomFieldDefinition> builder)
    {
        builder.ToTable("crm_custom_field_definitions");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.EntityType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.FieldKey)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.Label)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.DataType)
            .IsRequired();

        builder.Property(d => d.DefaultValue)
            .HasMaxLength(500);

        builder.HasIndex(d => new { d.TenantId, d.EntityType, d.FieldKey })
            .IsUnique();
    }
}

public class CustomFieldValueConfiguration : IEntityTypeConfiguration<CustomFieldValue>
{
    public void Configure(EntityTypeBuilder<CustomFieldValue> builder)
    {
        builder.ToTable("crm_custom_field_values");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.EntityType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.EntityId)
            .IsRequired();

        builder.Property(v => v.Value)
            .HasMaxLength(4000);

        builder.HasIndex(v => new { v.TenantId, v.EntityType, v.EntityId });

        builder.HasOne(v => v.Definition)
            .WithMany()
            .HasForeignKey(v => v.DefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
