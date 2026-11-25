using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class PipelineConfiguration : IEntityTypeConfiguration<Pipeline>
{
    public void Configure(EntityTypeBuilder<Pipeline> builder)
    {
        builder.ToTable("Pipelines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        
        builder.HasMany(x => x.Stages)
            .WithOne()
            .HasForeignKey(x => x.PipelineId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Metadata.FindNavigation(nameof(Pipeline.Stages))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
            
        builder.HasIndex(x => x.TenantId);
    }
}
